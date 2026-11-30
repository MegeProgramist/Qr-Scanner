using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using ZXing;
using ZXing.Common;

namespace QrScan
{
    /// <summary>
    /// Декодирует QR-код из вырезанной области экрана. Пробует несколько
    /// вариантов подготовки изображения, чтобы справиться с плотной обрезкой,
    /// инверсией цветов и низким контрастом.
    /// </summary>
    internal static class QrDecoder
    {
        public static List<string> Decode(Bitmap region)
        {
            List<string> found = new List<string>();
            if (region == null || region.Width < 8 || region.Height < 8)
                return found;

            List<Bitmap> candidates = new List<Bitmap>();
            try
            {
                candidates.Add(region); // исходник не освобождаем — он принадлежит вызывающему

                int pad = Math.Max(16, Math.Min(region.Width, region.Height) / 6);
                Bitmap padded = Pad(region, pad);
                candidates.Add(padded);
                candidates.Add(Resize(padded, 2));

                Bitmap inverted = Invert(padded);
                candidates.Add(inverted);

                Bitmap boosted = Contrast(padded);
                candidates.Add(boosted);
                candidates.Add(Resize(boosted, 2));

                foreach (Bitmap candidate in candidates)
                {
                    found = TryDecode(candidate);
                    if (found.Count > 0)
                        break;
                }
            }
            catch
            {
                // Любая ошибка обработки изображения — просто «не распознано».
            }
            finally
            {
                for (int i = 1; i < candidates.Count; i++)
                    candidates[i].Dispose();
            }

            return found;
        }

        private static List<string> TryDecode(Bitmap bitmap)
        {
            List<string> texts = new List<string>();

            int width;
            int height;
            byte[] rgb = GetBgr24(bitmap, out width, out height);
            if (rgb == null)
                return texts;

            string[] charsets = new string[] { "UTF-8", null };
            foreach (string charset in charsets)
            {
                try
                {
                    BarcodeReaderGeneric reader = new BarcodeReaderGeneric();
                    reader.AutoRotate = true;
                    reader.Options.TryHarder = true;
                    reader.Options.TryInverted = true;
                    reader.Options.PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE };
                    if (charset != null)
                        reader.Options.CharacterSet = charset;

                    Result[] results = reader.DecodeMultiple(
                        rgb, width, height, RGBLuminanceSource.BitmapFormat.BGR24);

                    if (results != null)
                    {
                        foreach (Result result in results)
                        {
                            if (result == null || string.IsNullOrEmpty(result.Text))
                                continue;
                            if (!texts.Contains(result.Text))
                                texts.Add(result.Text);
                        }
                    }
                }
                catch
                {
                    // Пробуем следующий вариант.
                }

                if (texts.Count > 0)
                    break;
            }

            return texts;
        }

        private static byte[] GetBgr24(Bitmap source, out int width, out int height)
        {
            width = source.Width;
            height = source.Height;

            using (Bitmap copy = new Bitmap(width, height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(copy))
                {
                    g.Clear(Color.White);
                    g.DrawImage(source, new Rectangle(0, 0, width, height),
                        new Rectangle(0, 0, source.Width, source.Height), GraphicsUnit.Pixel);
                }

                BitmapData data = copy.LockBits(new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                try
                {
                    int stride = data.Stride;
                    byte[] raw = new byte[stride * height];
                    Marshal.Copy(data.Scan0, raw, 0, raw.Length);

                    byte[] rgb = new byte[width * height * 3];
                    for (int y = 0; y < height; y++)
                        Buffer.BlockCopy(raw, y * stride, rgb, y * width * 3, width * 3);
                    return rgb;
                }
                finally
                {
                    copy.UnlockBits(data);
                }
            }
        }

        private static Bitmap Invert(Bitmap source)
        {
            Bitmap result = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb);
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

        private static Bitmap Pad(Bitmap source, int padding)
        {
            Bitmap result = new Bitmap(source.Width + padding * 2, source.Height + padding * 2,
                PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.Clear(Color.White);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(source, new Rectangle(padding, padding, source.Width, source.Height));
            }
            return result;
        }

        private static Bitmap Resize(Bitmap source, int factor)
        {            Bitmap result = new Bitmap(source.Width * factor, source.Height * factor,
                PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(source, new Rectangle(0, 0, result.Width, result.Height));
            }
            return result;
        }

        private static Bitmap Contrast(Bitmap source)
        {
            int width = source.Width;
            int height = source.Height;
            Bitmap result = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            Rectangle rect = new Rectangle(0, 0, width, height);

            BitmapData src = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            BitmapData dst = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                byte[] raw = new byte[src.Stride * height];
                Marshal.Copy(src.Scan0, raw, 0, raw.Length);

                byte[] gray = new byte[width * height];
                int min = 255;
                int max = 0;

                for (int y = 0; y < height; y++)
                {
                    int row = y * src.Stride;
                    for (int x = 0; x < width; x++)
                    {
                        int i = row + x * 3;
                        int value = (raw[i] * 29 + raw[i + 1] * 150 + raw[i + 2] * 77) >> 8;
                        gray[y * width + x] = (byte)value;
                        if (value < min) min = value;
                        if (value > max) max = value;
                    }
                }

                double scale = (max - min) < 8 ? 1.0 : 255.0 / (max - min);
                byte[] output = new byte[dst.Stride * height];

                for (int y = 0; y < height; y++)
                {
                    int row = y * dst.Stride;
                    for (int x = 0; x < width; x++)
                    {
                        int value = (int)((gray[y * width + x] - min) * scale);
                        if (value < 0) value = 0;
                        if (value > 255) value = 255;
                        int i = row + x * 3;
                        output[i] = (byte)value;
                        output[i + 1] = (byte)value;
                        output[i + 2] = (byte)value;
                    }
                }

                Marshal.Copy(output, 0, dst.Scan0, output.Length);
            }
            finally
            {
                source.UnlockBits(src);
                result.UnlockBits(dst);
            }

            return result;
        }
    }
}
