using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

// A sheet of A4 with one card: front and back side by side, to be cut out together, folded in the
// middle and glued. That way both sides fit on every printer. Pictures are JPEGs; the QR code is
// drawn as shapes, so it is sharp at any size. Many cards share landscape sheets, four on each.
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
    public const int CardsPerSheet = 4;
    private const float SheetGap = 14;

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
        DrawCard(page, "Front0", code, Left, Bottom);
        DrawSteps(page);
        return Write(new[] { front }, back, new[] { page.ToString() }, PageWidth, PageHeight);
    }

    public static byte[] WriteSheets(IReadOnlyList<Picture> fronts, IReadOnlyList<string> codes, Picture back)
    {
        float left = (PageHeight - 4 * CardWidth - SheetGap) / 2, bottom = (PageWidth - 2 * CardHeight - SheetGap) / 2;
        var pages = new List<string>();
        for (int start = 0; start < fronts.Count; start += CardsPerSheet)
        {
            var page = new StringBuilder();
            for (int i = start; i < fronts.Count && i < start + CardsPerSheet; i++)
                DrawCard(page, $"Front{i}", codes[i], left + (i - start) % 2 * (2 * CardWidth + SheetGap), bottom + (1 - (i - start) / 2) * (CardHeight + SheetGap));
            DrawText(page, string.Join("  ", Array.ConvertAll(Steps, step => Texts.Get(step))), 7, left, 2.5f);
            pages.Add(page.ToString());
        }
        return Write(fronts, back, pages, PageHeight, PageWidth);
    }

    // Objects: catalogue, pages, font, back, then the fronts and the pages with their contents.
    private static byte[] Write(IReadOnlyList<Picture> fronts, Picture back, IReadOnlyList<string> pages, float width, float height)
    {
        const int FirstFront = 5;
        int firstPage = FirstFront + fronts.Count;
        string pictures = string.Join(" ", fronts.Select((_, i) => $"/Front{i} {FirstFront + i} 0 R"));
        var objects = new List<byte[]>
        {
            ToBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            ToBytes($"<< /Type /Pages /Kids [{string.Join(" ", pages.Select((_, i) => $"{firstPage + 2 * i} 0 R"))}] /Count {pages.Count} >>"),
            ToBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            ToStream(Describe(back), back.Jpeg)
        };
        objects.AddRange(fronts.Select(front => ToStream(Describe(front), front.Jpeg)));
        for (int i = 0; i < pages.Count; i++)
        {
            objects.Add(ToBytes($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Points(width)} {Points(height)}] /Contents {firstPage + 2 * i + 1} 0 R /Resources << /Font << /Text 3 0 R >> /XObject << {pictures} /Back 4 0 R >> >> >>"));
            objects.Add(ToStream(string.Empty, ToBytes(pages[i])));
        }
        return Join(objects);
    }

    private static void DrawCard(StringBuilder page, string front, string code, float left, float bottom)
    {
        DrawPicture(page, front, left, bottom);
        DrawPicture(page, "Back", left + CardWidth, bottom);
        DrawCode(page, Encode(code), left + CardWidth * 1.5f, bottom + CardHeight / 2);
        DrawMarks(page, left, bottom);
    }

    // White on black like on the printed cards.
    public static BitMatrix Encode(string code) => new QRCodeWriter().encode(code, BarcodeFormat.QR_CODE, 0, 0, new Dictionary<EncodeHintType, object>
    {
        [EncodeHintType.MARGIN] = 0,
        [EncodeHintType.ERROR_CORRECTION] = ErrorCorrectionLevel.Q
    });

    private static void DrawPicture(StringBuilder page, string name, float x, float y) =>
        page.Append($"q {Points(CardWidth)} 0 0 {Points(CardHeight)} {Points(x)} {Points(y)} cm /{name} Do Q\n");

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
    private static void DrawMarks(StringBuilder page, float left, float bottom)
    {
        const float Gap = 1.5f, Length = 6;
        float right = left + 2 * CardWidth, top = bottom + CardHeight, middle = left + CardWidth;
        page.Append("0.5 w 0.45 G\n");
        foreach (float y in new[] { bottom, top })
        {
            DrawLine(page, left - Gap - Length, y, left - Gap, y);
            DrawLine(page, right + Gap, y, right + Gap + Length, y);
        }
        foreach (float x in new[] { left, right })
        {
            DrawLine(page, x, bottom - Gap - Length, x, bottom - Gap);
            DrawLine(page, x, top + Gap, x, top + Gap + Length);
        }
        page.Append("[3 2] 0 d\n");
        DrawLine(page, middle, bottom - Gap - Length, middle, bottom - Gap);
        DrawLine(page, middle, top + Gap, middle, top + Gap + Length);
        page.Append("[] 0 d\n");
    }

    private static void DrawLine(StringBuilder page, float x1, float y1, float x2, float y2) =>
        page.Append($"{Points(x1)} {Points(y1)} m {Points(x2)} {Points(y2)} l S\n");

    private static void DrawSteps(StringBuilder page)
    {
        for (int i = 0; i < Steps.Length; i++)
            DrawText(page, Texts.Get(Steps[i]), 11, Left, Bottom - 18 - i * 6.5f);
    }

    private static void DrawText(StringBuilder page, string text, int size, float x, float y) =>
        page.Append($"0.2 g BT /Text {size} Tf {Points(x)} {Points(y)} Td ({text.Replace("(", "\\(").Replace(")", "\\)")}) Tj ET\n");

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
