using UnityEngine;
using ZXing;
using ZXing.Common;

// Finds a QR code in a camera image. The web player has no threads, so each attempt has to be
// cheap: QR codes are found in any orientation without AutoRotate, and inverted codes are only
// tried on every third attempt.
public sealed class QrDecoder
{
    private const int InvertedInterval = 3;

    private readonly BarcodeReader _reader = new BarcodeReader
    {
        AutoRotate = false,
        Options = new DecodingOptions
        {
            PossibleFormats = new[] { BarcodeFormat.QR_CODE },
            TryHarder = true
        }
    };
    private int _attempts;

    // Expects rows from top to bottom. Returns null if no code was found.
    public string Decode(Color32[] pixels, int width, int height)
    {
        _reader.Options.TryInverted = ++_attempts % InvertedInterval == 0;
        return _reader.Decode(pixels, width, height)?.Text;
    }
}
