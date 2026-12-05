using SkiaSharp;

namespace tesseract_sharp
{
    /// <summary>
    /// Renders OCR word boxes onto an annotated PNG overlay.
    /// </summary>
    public static class OcrOverlay
    {
        /// <summary>
        /// Draws word bounding boxes and labels onto a copy of the source image.
        /// </summary>
        public static void RenderOverlay(string imagePath, string outputPng, OcrResult result)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
            ArgumentException.ThrowIfNullOrWhiteSpace(outputPng);
            ArgumentNullException.ThrowIfNull(result);

            if (result.Words is null || result.Words.Count == 0)
                throw new ArgumentException("Result must include words. Use OcrOptions.IncludeWords = true.", nameof(result));

            using SKBitmap bitmap = SKBitmap.Decode(imagePath)
                ?? throw new OcrException("Failed to decode image for overlay rendering.");
            using var canvas = new SKCanvas(bitmap);
            using var font = new SKFont(SKTypeface.Default, size: 14);
            using var textPaint = new SKPaint { IsAntialias = true };

            OcrWord word;
            SKColor color;
            SKRect rect;
            float textY;
            IReadOnlyList<OcrWord> words = result.Words;
            for (int i = 0; i < words.Count; i++)
            {
                word = words[i];
                color = ConfidenceColor(word.Confidence, word.FontAttributes?.IsBold == true);
                using var boxPaint = new SKPaint
                {
                    Color = color,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 2,
                    IsAntialias = true
                };

                rect = new SKRect(word.Left, word.Top, word.Right, word.Bottom);
                canvas.DrawRect(rect, boxPaint);

                textPaint.Color = color;
                textY = Math.Max(14, word.Top - 4);
                canvas.DrawText(word.Text, word.Left, textY, SKTextAlign.Left, font, textPaint);
            }

            string? directory = Path.GetDirectoryName(outputPng);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            SavePng(bitmap, outputPng);
        }

        /// <summary>
        /// Draws opaque black rectangles over words that look like PII in the OCR text.
        /// </summary>
        public static void RenderRedactedOverlay(string imagePath, string outputPng, OcrResult result)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
            ArgumentException.ThrowIfNullOrWhiteSpace(outputPng);
            ArgumentNullException.ThrowIfNull(result);

            string redacted = OcrPiiRedactor.RedactText(result.Text);
            using SKBitmap bitmap = SKBitmap.Decode(imagePath)
                ?? throw new OcrException("Failed to decode image for redaction overlay.");
            using var canvas = new SKCanvas(bitmap);
            using var paint = new SKPaint
            {
                Color = SKColors.Black,
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            if (result.Words is { Count: > 0 } words)
            {
                OcrWord word;
                string masked = string.Empty;
                for (int i = 0; i < words.Count; i++)
                {
                    word = words[i];
                    masked = OcrPiiRedactor.RedactText(word.Text);
                    if (string.Equals(masked, word.Text, StringComparison.Ordinal))
                        continue;
                    canvas.DrawRect(new SKRect(word.Left, word.Top, word.Right, word.Bottom), paint);
                }
            }
            else if (!string.Equals(redacted, result.Text, StringComparison.Ordinal))
            {
                // No word boxes — shade the whole image lightly to signal redaction occurred.
                using var shade = new SKPaint { Color = new SKColor(0, 0, 0, 80) };
                canvas.DrawRect(new SKRect(0, 0, bitmap.Width, bitmap.Height), shade);
            }

            SavePng(bitmap, outputPng);
        }

        private static void SavePng(SKBitmap bitmap, string outputPng)
        {
            string? directory = Path.GetDirectoryName(outputPng);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            using SKImage image = SKImage.FromBitmap(bitmap);
            using SKData data = image.Encode(SKEncodedImageFormat.Png, quality: 100);
            using FileStream stream = File.Open(outputPng, FileMode.Create, FileAccess.Write);
            data.SaveTo(stream);
        }

        private static SKColor ConfidenceColor(float confidence, bool bold)
        {
            SKColor baseColor = confidence switch
            {
                >= 80f => SKColors.LimeGreen,
                >= 60f => SKColors.Orange,
                _ => SKColors.Red
            };

            return bold ? SKColors.Blue : baseColor;
        }
    }
}
