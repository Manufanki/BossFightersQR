using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using ZXing;
using ZXing.QrCode;

// Camera choice, image preparation and QR decoding without a real camera.
public class CameraTests
{
    private static readonly CameraInfo Rear = new CameraInfo("Rückkamera", false);
    private static readonly CameraInfo Front = new CameraInfo("Frontkamera", true);

    [Test]
    public void PhonesPreferTheFrontCamera()
    {
        Assert.That(CameraSelection.Choose(new[] { Rear, Front }, "", true, 0), Is.EqualTo(1));
        Assert.That(CameraSelection.Choose(new[] { Front, Rear }, null, true, 1), Is.EqualTo(0));
        Assert.That(CameraSelection.Choose(new[] { Rear }, "", true, 0), Is.EqualTo(0), "Better any camera than none");
    }

    [Test]
    public void DesktopsUseTheConfiguredWebcam()
    {
        Assert.That(CameraSelection.Choose(new[] { Rear, Front }, "", false, 0), Is.EqualTo(0));
        Assert.That(CameraSelection.Choose(new[] { Rear, Front }, "", false, 7), Is.EqualTo(0), "Configured camera is gone");
    }

    [Test]
    public void TheCameraChosenLastTimeWins()
    {
        Assert.That(CameraSelection.Choose(new[] { Rear, Front }, Rear.Name, true, 1), Is.EqualTo(0));
        Assert.That(CameraSelection.Choose(new[] { Rear, Front }, "unplugged", true, 0), Is.EqualTo(1));
        Assert.That(CameraSelection.Choose(new CameraInfo[0], Rear.Name, true, 0), Is.EqualTo(-1));
    }

    [TestCase(0, 3, 1)]
    [TestCase(2, 3, 0)]
    [TestCase(-1, 2, 0)]
    [TestCase(0, 0, -1)]
    public void SwitchingCyclesThroughAllCameras(int current, int count, int expected) =>
        Assert.That(CameraSelection.Next(current, count), Is.EqualTo(expected));

    // The upright picture is "AB" above "CD". A phone sensor delivers it turned; Unity reports
    // the clockwise rotation that makes it upright again and stores the bottom row first.
    [TestCase(0, false, "CDAB")]
    [TestCase(0, true, "ABCD")]
    [TestCase(90, false, "ACBD", Description = "Raw rows top-down: BD, AC")]
    [TestCase(180, false, "BADC", Description = "Raw rows top-down: DC, BA")]
    [TestCase(270, false, "DBCA", Description = "Raw rows top-down: CA, DB")]
    public void MakesTheImageUpright(int rotation, bool mirrored, string stored)
    {
        var source = new Color32[4];
        for (int i = 0; i < 4; i++)
            source[i].r = (byte)stored[i];

        var target = new Color32[4];
        CameraImage.CopyCentreSquare(source, 2, 2, rotation, mirrored, target, 2);

        Assert.That($"{(char)target[0].r}{(char)target[1].r}{(char)target[2].r}{(char)target[3].r}", Is.EqualTo("ABCD"));
    }

    // A front camera shows about 30 cm at a distance of 30 cm, so a 2 cm code covers about 70 of
    // 1080 pixels. The scanner looks at the whole picture and at its centre in turn.
    [TestCase(1920, 1080, 70)]
    [TestCase(1080, 1920, 70)]
    [TestCase(1920, 1080, 900)]
    [TestCase(1280, 720, 70)]
    public void ReadsNearAndDistantCards(int width, int height, int codeSize)
    {
        Color32[] camera = Picture(width, height, codeSize, "NQAAAA==");
        var decoder = new QrDecoder();
        string text = null;
        foreach (float section in new[] { 0.6f, 1f })
        {
            var square = new Color32[640 * 640];
            CameraImage.CopyCentreSquare(camera, width, height, 0, true, square, 640, section);
            text ??= decoder.Decode(square, 640, 640);
        }

        Assert.That(text, Is.EqualTo("NQAAAA=="));
    }

    [Test]
    public void DecodesInvertedCodesWithinThreeAttempts()
    {
        Color32[] picture = Picture(640, 640, 300, "NQAAAA==");
        for (int i = 0; i < picture.Length; i++)
            picture[i] = new Color32((byte)(255 - picture[i].r), (byte)(255 - picture[i].g), (byte)(255 - picture[i].b), 255);

        var decoder = new QrDecoder();
        Assert.That(decoder.Decode(picture, 640, 640) ?? decoder.Decode(picture, 640, 640) ?? decoder.Decode(picture, 640, 640),
            Is.EqualTo("NQAAAA=="));
    }

    [Test]
    public void AnEmptyImageIsRejectedQuickly()
    {
        var noise = new Color32[640 * 640];
        var random = new SystemRandom(3);
        for (int i = 0; i < noise.Length; i++)
            noise[i] = new Color32((byte)random.Range(90, 160), (byte)random.Range(90, 160), (byte)random.Range(90, 160), 255);

        var decoder = new QrDecoder();
        decoder.Decode(noise, 640, 640);
        Stopwatch watch = Stopwatch.StartNew();
        for (int i = 0; i < 9; i++)
            Assert.That(decoder.Decode(noise, 640, 640), Is.Null);

        TestContext.WriteLine($"DECODE {watch.ElapsedMilliseconds / 9f:0.0} ms per attempt");
        Assert.That(watch.ElapsedMilliseconds / 9, Is.LessThan(150));
    }

    private static Color32[] Picture(int width, int height, int codeSize, string text)
    {
        var writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions { Width = codeSize, Height = codeSize, Margin = 2 }
        };
        Color32[] code = writer.Write(text);
        int size = Mathf.RoundToInt(Mathf.Sqrt(code.Length));

        // ZXing's Unity writer stores the bottom row first; write it top-down here.
        var picture = new Color32[width * height];
        for (int i = 0; i < picture.Length; i++)
            picture[i] = new Color32(200, 200, 200, 255);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                picture[((height - size) / 2 + y) * width + (width - size) / 2 + x] = code[(size - 1 - y) * size + x];
        return picture;
    }
}
