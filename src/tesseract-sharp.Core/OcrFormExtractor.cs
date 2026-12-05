namespace tesseract_sharp.Core
{
    /// <summary>
    /// Heuristic label/value form field extractor from OCR lines or words.
    /// </summary>
    public static class OcrFormExtractor
    {
        public static OcrFormResult Extract(OcrResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            var fields = new List<OcrKeyValue>();

            if (result.Lines is { Count: > 0 })
            {
                foreach (OcrLine line in result.Lines)
                    TryAddFromText(fields, line.Text, new OcrRect(line.Left, line.Top, Math.Max(0, line.Right - line.Left), Math.Max(0, line.Bottom - line.Top)));
            }
            else
            {
                foreach (string rawLine in result.Text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
                    TryAddFromText(fields, rawLine, null);
            }

            // Proximity: left label / right value on same baseline using words.
            if (result.Words is { Count: > 0 })
                AddProximityPairs(fields, result.Words);

            return new OcrFormResult { Fields = fields, Source = result };
        }

        private static void TryAddFromText(List<OcrKeyValue> fields, string text, OcrRect? bounds)
        {
            string trimmed = text.Trim();
            int sep = trimmed.IndexOf(':');
            if (sep <= 0 || sep >= trimmed.Length - 1)
                sep = trimmed.IndexOf('=');
            if (sep <= 0 || sep >= trimmed.Length - 1)
                return;

            string key = trimmed[..sep].Trim();
            string value = trimmed[(sep + 1)..].Trim();
            if (key.Length == 0 || value.Length == 0)
                return;

            if (fields.Any(f => string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase)
                && string.Equals(f.Value, value, StringComparison.OrdinalIgnoreCase)))
                return;

            fields.Add(new OcrKeyValue { Key = key, Value = value, KeyBounds = bounds, ValueBounds = bounds });
        }

        private static void AddProximityPairs(List<OcrKeyValue> fields, IReadOnlyList<OcrWord> words)
        {
            var ordered = words.OrderBy(w => (w.Top + w.Bottom) / 2).ThenBy(w => w.Left).ToList();
            for (int i = 0; i < ordered.Count - 1; i++)
            {
                OcrWord left = ordered[i];
                OcrWord right = ordered[i + 1];
                int midYLeft = (left.Top + left.Bottom) / 2;
                int midYRight = (right.Top + right.Bottom) / 2;
                if (Math.Abs(midYLeft - midYRight) > Math.Max(12, (left.Bottom - left.Top)))
                    continue;
                if (right.Left < left.Right)
                    continue;

                string key = left.Text.Trim().TrimEnd(':', '=');
                string value = right.Text.Trim();
                if (key.Length < 2 || value.Length == 0)
                    continue;
                if (!left.Text.Contains(':') && !left.Text.Contains('=') && key.Length > 24)
                    continue;

                if (fields.Any(f => string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase)))
                    continue;

                fields.Add(new OcrKeyValue
                {
                    Key = key,
                    Value = value,
                    KeyBounds = new OcrRect(left.Left, left.Top, left.Right - left.Left, left.Bottom - left.Top),
                    ValueBounds = new OcrRect(right.Left, right.Top, right.Right - right.Left, right.Bottom - right.Top)
                });
            }
        }
    }
}