using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace Ring
{
    // The native recognizer is used only for a submitted crop. No clipboard,
    // temporary file, screen polling, PowerShell subprocess or network access.
    internal static class Ocr
    {
        public static Task<string> Read(Bitmap crop)
        {
            return Task.Run(async delegate
            {
                try
                {
                    if (crop == null || crop.Width < 2 || crop.Height < 2)
                        throw new InvalidOperationException("请框选需要识别的文字。");
                    OcrEngine engine = null;
                    foreach (var lang in OcrEngine.AvailableRecognizerLanguages)
                    {
                        if (lang.LanguageTag.StartsWith("en-", StringComparison.OrdinalIgnoreCase))
                        {
                            engine = OcrEngine.TryCreateFromLanguage(lang);
                            if (engine != null) break;
                        }
                    }
                    if (engine == null) engine = OcrEngine.TryCreateFromUserProfileLanguages();
                    if (engine == null)
                    {
                        foreach (var lang in OcrEngine.AvailableRecognizerLanguages)
                        {
                            engine = OcrEngine.TryCreateFromLanguage(lang);
                            if (engine != null) break;
                        }
                    }
                    if (engine == null)
                        throw new InvalidOperationException("系统未安装 OCR 语言包。请在 Windows 语言设置中添加英语（美国）的光学字符识别。");
                    using (var image = Prepare(crop))
                    {
                        var result = await Recognize(engine, image).ConfigureAwait(false);
                        var text = new StringBuilder();
                        foreach (var line in result.Lines)
                        {
                            string cleaned = Clean(JoinWords(line));
                            if (cleaned.Length != 0) text.AppendLine(cleaned);
                        }
                        if (text.Length == 0)
                            throw new InvalidOperationException("未识别到文字，请放大页面或重新框选。");
                        return text.ToString().Trim();
                    }
                }
                catch (COMException ex)
                {
                    throw new InvalidOperationException("Windows 文字识别失败，请检查 OCR 语言包或缩小选区。", ex);
                }
            });
        }

        // Use WinRT's completion notification directly. This also allows builds
        // with the OS metadata, without a Windows SDK reference assembly.
        static Task<OcrResult> Recognize(OcrEngine engine, SoftwareBitmap image)
        {
            var done = new TaskCompletionSource<OcrResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var operation = engine.RecognizeAsync(image);
            operation.Completed = delegate(Windows.Foundation.IAsyncOperation<OcrResult> sender, Windows.Foundation.AsyncStatus status)
            {
                try { done.TrySetResult(sender.GetResults()); }
                catch (Exception e) { done.TrySetException(e); }
            };
            return done.Task;
        }

        static SoftwareBitmap Prepare(Bitmap crop)
        {
            const int pad = 12;
            double scale = crop.Height < 42 ? 1.35 : 1.25;
            double max = OcrEngine.MaxImageDimension - 2 * pad;
            scale = Math.Min(scale, max / Math.Max(crop.Width, crop.Height));
            scale = Math.Min(scale, Math.Sqrt(4000000.0 / crop.Width / crop.Height));
            int w = Math.Max(1, (int)(crop.Width * scale));
            int h = Math.Max(1, (int)(crop.Height * scale));
            int width = w + 2 * pad, height = h + 2 * pad;
            var gray = new byte[width * height];
            using (var resized = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(resized))
                using (var attrs = new ImageAttributes())
                {
                    attrs.SetWrapMode(WrapMode.TileFlipXY);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(crop, new Rectangle(0, 0, w, h), 0, 0,
                        crop.Width, crop.Height, GraphicsUnit.Pixel, attrs);
                }
                var data = resized.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                long brightness = 0;
                try
                {
                    var row = new byte[w * 4];
                    for (int y = 0; y < h; y++)
                    {
                        Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                        int offset = (y + pad) * width + pad;
                        for (int x = 0; x < row.Length; x += 4)
                        {
                            byte v = (byte)((row[x] + 2 * row[x + 1] + row[x + 2]) >> 2);
                            gray[offset++] = v;
                            brightness += v;
                        }
                    }
                }
                finally { resized.UnlockBits(data); }

                // Normalize dark reading modes and surround tightly cropped
                // letters with a neutral border from the average image tone.
                bool invert = brightness < 128L * w * h;
                byte background = (byte)(brightness / (w * h));
                for (int y = 0; y < height; y++)
                {
                    int i = y * width;
                    int border = (y < pad || y >= h + pad) ? width : pad;
                    for (int j = 0; j < border; j++) gray[i + j] = background;
                    for (int j = width - pad; j < width; j++) gray[i + j] = background;
                }
                if (invert) for (int i = 0; i < gray.Length; i++) gray[i] = (byte)(255 - gray[i]);
            }
            using (var writer = new DataWriter())
            {
                writer.WriteBytes(gray);
                return SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(), BitmapPixelFormat.Gray8, width, height, BitmapAlphaMode.Ignore);
            }
        }

        static bool Latin(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        static string JoinWords(OcrLine line)
        {
            // The Chinese model occasionally inserts a token boundary inside
            // a Latin word. Keep the real gaps, not every token separator.
            var joined = new StringBuilder();
            double previousRight = 0, previousHeight = 0;
            foreach (var word in line.Words)
            {
                string part = word.Text.Trim();
                if (part.Length == 0) continue;
                var rect = word.BoundingRect;
                if (joined.Length > 0)
                {
                    double gap = rect.X - previousRight;
                    bool tight = gap >= -1 && gap <= Math.Max(2, Math.Max(previousHeight, rect.Height) * 0.21);
                    if (!(tight && Latin(joined[joined.Length - 1]) && Latin(part[0]))) joined.Append(' ');
                }
                joined.Append(part);
                previousRight = rect.Right;
                previousHeight = rect.Height;
            }
            return joined.ToString();
        }

        static string Clean(string line)
        {
            // Windows' Chinese model may segment each ideograph separately
            // and use a full-width dot inside an English decimal number.
            string s = Regex.Replace(line.Trim(), @"(?<=[\u3400-\u9fff]) +(?=[\u3400-\u9fff])", "");
            s = Regex.Replace(s, @"(?<=\d) *[.．] *(?=\d)", ".");
            s = Regex.Replace(s, @" +([，。．！？；：、）】,.:;!?)\]])", "$1");
            s = Regex.Replace(s, @"([（【(\[]) +", "$1");
            int latin = 0, han = 0;
            foreach (char c in s)
            {
                if (Latin(c)) latin++;
                if (c >= '\u3400' && c <= '\u9fff') han++;
            }
            if (latin > 3 * han)
                s = s.Replace('．', '.').Replace('（', '(').Replace('）', ')').Replace('，', ',').Replace('；', ';').Replace('：', ':').Replace('？', '?');
            return s;
        }
    }
}
