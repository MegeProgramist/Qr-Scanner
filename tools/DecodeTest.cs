using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using QrScan;
using ZXing;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

internal static class DecodeTest
{
    private enum Variant
    {
        Plain,
        TightCrop,
        Inverted,
        Scaled,
        WashedOut,
        OnScreen,
        Noisy
    }

    private static int failures;

    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        Run("URL", "https://example.com/path?x=1&y=2", Variant.Plain);
        Run("URL tight crop", "https://example.com/path?x=1&y=2", Variant.TightCrop);
        Run("URL inverted", "https://example.com/path?x=1&y=2", Variant.Inverted);
        Run("URL scaled", "https://example.com/path?x=1&y=2", Variant.Scaled);
        Run("URL washed out", "https://example.com/path?x=1&y=2", Variant.WashedOut);
        Run("URL on screen", "https://example.com/path?x=1&y=2", Variant.OnScreen);
        Run("URL noisy", "https://example.com/path?x=1&y=2", Variant.Noisy);
        Run("Cyrillic", "Привет, мир! Тест QR-кода 123", Variant.Plain);
        Run("Cyrillic tight", "Привет, мир! Тест QR-кода 123", Variant.TightCrop);
        Run("Wi-Fi", "WIFI:T:WPA;S:MyNet;P:secret123;;", Variant.Plain);
        Run("vCard", "BEGIN:VCARD\r\nVERSION:3.0\r\nFN:Иван\r\nTEL:+79001234567\r\nEND:VCARD", Variant.Plain);
        Run("Long text", new string('A', 500), Variant.Plain);

        Console.WriteLine();
        Console.WriteLine(failures == 0 ? "ALL PASSED" : "FAILURES: " + failures);
        return failures == 0 ? 0 : 1;
    }

    private static void Run(string name, string payload, Variant variant)
    {
        try
        {
            using (Bitmap qr = MakeQr(payload))
            using (Bitmap input = Prepare(qr, variant))
            {
                List<string> results = QrDecoder.Decode(input);
                bool ok = results.Count > 0 && results.Contains(payload);
                string shown = results.Count > 0 ? results[0] : "<не распознано>";
                if (shown.Length > 60)
                    shown = shown.Substring(0, 60) + "…";
                Console.WriteLine((ok ? "PASS" : "FAIL") + "  " + name + "  ->  " + shown);
                if (!ok)
                    failures++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL  " + name + "  ->  " + ex.GetType().Name + ": " + ex.Message);
            failures++;
        }
    }

    private static Bitmap MakeQr(string payload)
    {
        BarcodeWriter writer = new BarcodeWriter();
        writer.Format = BarcodeFormat.QR_CODE;
        writer.Options = new QrCodeEncodingOptions
        {
            Width = 400,
            Height = 400,
            Margin = 4,
            CharacterSet = "UTF-8",
            ErrorCorrection = ErrorCorrectionLevel.M
        };
        return writer.Write(payload);
    }

    private static Bitmap Prepare(Bitmap qr, Variant variant)
    {
        switch (variant)
        {
            case Variant.Plain:
                return Crop(qr, 1);

            case Variant.TightCrop:
                return Crop(qr, (int)(qr.Width * 0.13));

            case Variant.Inverted:
                return Invert(qr);

            case Variant.Scaled:
            {
                Bitmap scaled;
                using (Bitmap canvas = new Bitmap(900, 700))
                {
                    using (Graphics g = Graphics.FromImage(canvas))
                    {
                        g.Clear(Color.White);
                        int size = (int)(qr.Width * 0.55);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(qr, new Rectangle(300, 200, size, size));
                    }
                    scaled = Crop(canvas, 0, new Rectangle(280, 180, 360, 360));
                }
                return scaled;
            }

            case Variant.WashedOut:
            {
                Bitmap washed = new Bitmap(qr.Width, qr.Height);
                using (Graphics g = Graphics.FromImage(washed))
                {
                    g.DrawImage(qr, 0, 0);
                    using (SolidBrush overlay = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                        g.FillRectangle(overlay, 0, 0, qr.Width, qr.Height);
                }
                return washed;
            }

            case Variant.OnScreen:
            {
                Bitmap shot = new Bitmap(900, 650);
                using (Graphics g = Graphics.FromImage(shot))
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(
                        new Rectangle(0, 0, 900, 650), Color.FromArgb(40, 60, 90), Color.FromArgb(180, 190, 200), 45f))
                        g.FillRectangle(bg, 0, 0, 900, 650);

                    using (SolidBrush panel = new SolidBrush(Color.White))
                        g.FillRectangle(panel, 320, 190, 300, 300);
                    g.DrawImage(qr, new Rectangle(340, 210, 260, 260));
                }
                Bitmap cropped = Crop(shot, 0, new Rectangle(300, 170, 340, 340));
                shot.Dispose();
                return cropped;
            }

            case Variant.Noisy:
            {
                Bitmap noisy = new Bitmap(qr.Width, qr.Height);
                using (Graphics g = Graphics.FromImage(noisy))
                {
                    g.DrawImage(qr, 0, 0);
                    Random random = new Random(1234);
                    using (Pen pen = new Pen(Color.FromArgb(60, 0, 0, 0), 1))
                    {
                        for (int i = 0; i < 40; i++)
                        {
                            int y = random.Next(qr.Height);
                            g.DrawLine(pen, 0, y, qr.Width, y + random.Next(-10, 10));
                        }
                    }
                }
                return noisy;
            }
        }

        throw new ArgumentOutOfRangeException("variant");
    }

    private static Bitmap Crop(Bitmap source, int inset)
    {
        return Crop(source, 0, new Rectangle(inset, inset,
            source.Width - inset * 2, source.Height - inset * 2));
    }

    private static Bitmap Crop(Bitmap source, int unused, Rectangle rect)
    {
        Bitmap result = new Bitmap(rect.Width, rect.Height);
        using (Graphics g = Graphics.FromImage(result))
            g.DrawImage(source, new Rectangle(0, 0, rect.Width, rect.Height), rect, GraphicsUnit.Pixel);
        return result;
    }

    private static Bitmap Invert(Bitmap source)
    {
        Bitmap result = new Bitmap(source.Width, source.Height);
        using (Graphics g = Graphics.FromImage(result))
        using (ImageAttributes attributes = new ImageAttributes())
        {
            ColorMatrix matrix = new ColorMatrix(new float[][]
            {
                new float[] { -1, 0, 0, 0, 0 },
                new float[] { 0, -1, 0, 0, 0 },
                new float[] { 0, 0, -1, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 1, 1, 1, 0, 1 }
            });
            attributes.SetColorMatrix(matrix);
            g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height),
                0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
        }
        return result;
    }
}
