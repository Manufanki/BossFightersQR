using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

// A sheet of A4 with one card: front and back side by side, to be cut out together, folded in the
// middle and glued. That way both sides fit on every printer. Pictures are JPEGs; the QR code is
// drawn as shapes, so it is sharp at any size.
public static class CardPdf
{
    // All in millimetres. The card has the size of the printed ones.
    public const float CardWidth = 63;
    public const float CardHeight = 88;
    private const float PageWidth = 210;
    private const float PageHeight = 297;
    private const float Module = 0.95f;
    private const float PointsPerMillimetre = 72 / 25.4f;
    private const float Left = (PageWidth - 2 * CardWidth) / 2;
    private const float Bottom = PageHeight - 45 - CardHeight;

    [TextSource] private static readonly string[] Steps =
    {
        "1. In Originalgröße (100 %) drucken, am besten auf festem Papier.",
        "2. Beide Seiten zusammen an den Eckmarken ausschneiden.",
        "3. An der Linie in der Mitte nach hinten falten und zusammenkleben."
    };

    public struct Picture
    {
        public byte[] Jpeg;
        public int Width;
        public int Height;
    }

    public static byte[] Write(Picture front, Picture back, string code)
    {
        var page = new StringBuilder();
        DrawPicture(page, "Front", Left);
        DrawPicture(page, "Back", Left + CardWidth);
        DrawCode(page, Encode(code), Left + CardWidth * 1.5f, Bottom + CardHeight / 2);
        DrawMarks(page);
        DrawSteps(page);

        var objects = new List<byte[]>
        {
            ToBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            ToBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            ToBytes($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Points(PageWidth)} {Points(PageHeight)}] /Contents 4 0 R /Resources << /Font << /Text 5 0 R >> /XObject << /Front 6 0 R /Back 7 0 R >> >> >>"),
            ToStream(string.Empty, ToBytes(page.ToString())),
            ToBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            ToStream(Describe(front), front.Jpeg),
            ToStream(Describe(back), back.Jpeg)
        };
        return Join(objects);
    }

    // White on black like on the printed cards.
    public static BitMatrix Encode(string code) => new QRCodeWriter().encode(code, BarcodeFormat.QR_CODE, 0, 0, new Dictionary<EncodeHintType, object>
    {
        [EncodeHintType.MARGIN] = 0,
        [EncodeHintType.ERROR_CORRECTION] = ErrorCorrectionLevel.Q
    });

    private static void DrawPicture(StringBuilder page, string name, float x) =>
        page.Append($"q {Points(CardWidth)} 0 0 {Points(CardHeight)} {Points(x)} {Points(Bottom)} cm /{name} Do Q\n");

    // Stands on its corner.
    private static void DrawCode(StringBuilder page, BitMatrix code, float centreX, float centreY)
    {
        string turn = Number(Math.Sqrt(0.5));
        page.Append($"q 1 g {turn} {turn} -{turn} {turn} {Points(centreX)} {Points(centreY)} cm\n");
        for (int y = 0; y < code.Height; y++)
            for (int x = 0; x < code.Width; x++)
            {
                if (!code[x, y])
                    continue;
                int start = x;
                while (x + 1 < code.Width && code[x + 1, y])
                    x++;
                // A little overlap, or some viewers show thin lines between the rows.
                page.Append($"{Points((start - code.Width / 2f) * Module)} {Points((code.Height / 2f - y - 1) * Module)} {Points((x - start + 1) * Module)} {Points(Module * 1.02f)} re\n");
            }
        page.Append("f Q\n");
    }

    // Outside of the card, so nothing of them is left after cutting.
    private static void DrawMarks(StringBuilder page)
    {
        const float Gap = 1.5f, Length = 6;
        float right = Left + 2 * CardWidth, top = Bottom + CardHeight, middle = Left + CardWidth;
        page.Append("0.5 w 0.45 G\n");
        foreach (float y in new[] { Bottom, top })
        {
            DrawLine(page, Left - Gap - Length, y, Left - Gap, y);
            DrawLine(page, right + Gap, y, right + Gap + Length, y);
        }
        foreach (float x in new[] { Left, right })
        {
            DrawLine(page, x, Bottom - Gap - Length, x, Bottom - Gap);
            DrawLine(page, x, top + Gap, x, top + Gap + Length);
        }
        page.Append("[3 2] 0 d\n");
        DrawLine(page, middle, Bottom - Gap - Length, middle, Bottom - Gap);
        DrawLine(page, middle, top + Gap, middle, top + Gap + Length);
        page.Append("[] 0 d\n");
    }

    private static void DrawLine(StringBuilder page, float x1, float y1, float x2, float y2) =>
        page.Append($"{Points(x1)} {Points(y1)} m {Points(x2)} {Points(y2)} l S\n");

    private static void DrawSteps(StringBuilder page)
    {
        page.Append("0.2 g\n");
        for (int i = 0; i < Steps.Length; i++)
            page.Append($"BT /Text 11 Tf {Points(Left)} {Points(Bottom - 18 - i * 6.5f)} Td ({Texts.Get(Steps[i]).Replace("(", "\\(").Replace(")", "\\)")}) Tj ET\n");
    }

    private static string Points(float millimetres) => Number(millimetres * PointsPerMillimetre);
    private static string Number(double number) => number.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Describe(Picture picture) =>
        $"/Type /XObject /Subtype /Image /Width {picture.Width} /Height {picture.Height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode ";

    private static byte[] ToStream(string description, byte[] content)
    {
        using var stream = new MemoryStream();
        Append(stream, ToBytes($"<< {description}/Length {content.Length} >>\nstream\n"));
        Append(stream, content);
        Append(stream, ToBytes("\nendstream"));
        return stream.ToArray();
    }

    // The letters used here have the same numbers in the encoding of the font.
    private static byte[] ToBytes(string text)
    {
        var bytes = new byte[text.Length];
        for (int i = 0; i < text.Length; i++)
            bytes[i] = (byte)text[i];
        return bytes;
    }

    private static void Append(Stream stream, byte[] bytes) => stream.Write(bytes, 0, bytes.Length);

    // The end of the file lists where every object starts.
    private static byte[] Join(List<byte[]> objects)
    {
        using var file = new MemoryStream();
        Append(file, ToBytes("%PDF-1.4\n%\u00e2\u00e3\u00cf\u00d3\n"));
        var starts = new List<long>();
        for (int i = 0; i < objects.Count; i++)
        {
            starts.Add(file.Position);
            Append(file, ToBytes($"{i + 1} 0 obj\n"));
            Append(file, objects[i]);
            Append(file, ToBytes("\nendobj\n"));
        }
        long table = file.Position;
        Append(file, ToBytes($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (long start in starts)
            Append(file, ToBytes($"{start:D10} 00000 n \n"));
        Append(file, ToBytes($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{table}\n%%EOF\n"));
        return file.ToArray();
    }
}
