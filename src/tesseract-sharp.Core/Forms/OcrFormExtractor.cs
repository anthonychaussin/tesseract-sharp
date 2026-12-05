namespace tesseract_sharp.Core
{
    /// <summary>
    /// Heuristic label/value form field extractor from OCR lines or words.
    /// </summary>
    public static class OcrFormExtractor
    {
        /// <summary>
        /// Extracts form fields from an existing OCR result.
        /// </summary>
        public static OcrFormResult Extract(OcrResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            var fields = new List<OcrKeyValue>(16);

            if (result.Lines is { Count: > 0 })
            {
                OcrLine line;
                for (int i = 0; i < result.Lines.Count; i++)
                {
                    line = result.Lines[i];
                    TryAddFromText(
                        fields,
                        line.Text,
                        new OcrRect(line.Left, line.Top, Math.Max(0, line.Right - line.Left), Math.Max(0, line.Bottom - line.Top)));
                }
            }
            else
            {
                ReadOnlySpan<char> text = result.Text.AsSpan();
                int start = 0;
                for (int i = 0; i <= text.Length; i++)
                {
                    if (i == text.Length || text[i] is '\r' or '\n')
                    {
                        if (i > start)
                            TryAddFromText(fields, text[start..i].ToString(), null);
                        start = i + 1;
                    }
                }
            }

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

            if (ContainsPair(fields, key, value))
                return;

            fields.Add(new OcrKeyValue { Key = key, Value = value, KeyBounds = bounds, ValueBounds = bounds });
        }

        private static void AddProximityPairs(List<OcrKeyValue> fields, IReadOnlyList<OcrWord> words)
        {
            int count = words.Count;
            if (count < 2)
                return;

            OcrWord[] ordered = System.Buffers.ArrayPool<OcrWord>.Shared.Rent(count);
            try
            {
                for (int i = 0; i < count; i++)
                    ordered[i] = words[i];

                ordered.AsSpan(0, count).Sort(static (a, b) =>
                {
                    int cy = ((a.Top + a.Bottom) / 2).CompareTo((b.Top + b.Bottom) / 2);
                    return cy != 0 ? cy : a.Left.CompareTo(b.Left);
                });

                OcrWord left = ordered[0];
                OcrWord right = ordered[1];
                int midYLeft = (left.Top + left.Bottom) / 2;
                int midYRight = (right.Top + right.Bottom) / 2;
                string key = string.Empty;
                string value = string.Empty;

                for (int i = 0; i < count - 1; i++)
                {
                    left = ordered[i];
                    right = ordered[i + 1];
                    midYLeft = (left.Top + left.Bottom) / 2;
                    midYRight = (right.Top + right.Bottom) / 2;

                    if (Math.Abs(midYLeft - midYRight) > Math.Max(12, left.Bottom - left.Top))
                        continue;
                    if (right.Left < left.Right)
                        continue;

                    key = left.Text.Trim().TrimEnd(':', '=');
                    value = right.Text.Trim();

                    if (key.Length < 2 || value.Length == 0)
                        continue;
                    if (!left.Text.Contains(':') && !left.Text.Contains('=') && key.Length > 24)
                        continue;

                    if (ContainsKey(fields, key))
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
            finally
            {
                Array.Clear(ordered, 0, count);
                System.Buffers.ArrayPool<OcrWord>.Shared.Return(ordered);
            }
        }

        private static bool ContainsPair(List<OcrKeyValue> fields, string key, string value)
        {
            OcrKeyValue f;
            for (int i = 0; i < fields.Count; i++)
            {
                f = fields[i];
                if (string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(f.Value, value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsKey(List<OcrKeyValue> fields, string key)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                if (string.Equals(fields[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
