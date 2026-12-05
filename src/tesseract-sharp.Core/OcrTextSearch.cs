using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Pure managed text search helpers over OCR output.
    /// </summary>
    public static class OcrTextSearch
    {
        /// <summary>
        /// Returns whether <paramref name="haystack"/> contains <paramref name="needle"/>.
        /// </summary>
        public static bool Contains(string haystack, string needle, StringComparison comparison = StringComparison.OrdinalIgnoreCase)
        {
            ArgumentNullException.ThrowIfNull(haystack);
            ArgumentNullException.ThrowIfNull(needle);
            return haystack.Contains(needle, comparison);
        }

        /// <summary>
        /// Finds all occurrences of <paramref name="needle"/> in text, optionally enriching
        /// matches with bounding boxes from <paramref name="words"/>.
        /// </summary>
        public static IReadOnlyList<OcrMatch> FindText(
            string text,
            string needle,
            StringComparison comparison = StringComparison.OrdinalIgnoreCase,
            IReadOnlyList<OcrWord>? words = null)
        {
            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(needle);

            if (needle.Length == 0)
                return Array.Empty<OcrMatch>();

            var matches = new List<OcrMatch>();
            int start = 0;
            while (start <= text.Length - needle.Length)
            {
                int index = text.IndexOf(needle, start, comparison);
                if (index < 0)
                    break;

                OcrMatch match = CreateMatch(text, index, needle.Length, words);
                matches.Add(match);
                start = index + Math.Max(1, needle.Length);
            }

            return matches;
        }

        /// <summary>
        /// Finds all regex matches in text, optionally enriching with word bounding boxes.
        /// </summary>
        public static IReadOnlyList<OcrMatch> FindMatches(
            string text,
            Regex pattern,
            IReadOnlyList<OcrWord>? words = null)
        {
            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(pattern);

            var matches = new List<OcrMatch>();
            foreach (Match m in pattern.Matches(text))
            {
                if (!m.Success || m.Length == 0)
                    continue;

                matches.Add(CreateMatch(text, m.Index, m.Length, words));
            }

            return matches;
        }

        private static OcrMatch CreateMatch(string text, int index, int length, IReadOnlyList<OcrWord>? words)
        {
            string value = text.Substring(index, length);
            int? left = null, top = null, right = null, bottom = null;

            if (words is { Count: > 0 })
            {
                // Map character span back onto word spans by walking concatenated word text with spaces.
                int cursor = 0;
                var overlapping = new List<OcrWord>();
                for (int i = 0; i < words.Count; i++)
                {
                    OcrWord word = words[i];
                    int wordStart = cursor;
                    int wordEnd = cursor + word.Text.Length;

                    if (wordEnd > index && wordStart < index + length)
                        overlapping.Add(word);

                    cursor = wordEnd;
                    if (i < words.Count - 1)
                        cursor++; // assume single space between words as in typical OCR text
                }

                // Fallback: match by word text containment when index mapping fails.
                if (overlapping.Count == 0)
                {
                    overlapping.AddRange(words.Where(w =>
                        value.Contains(w.Text, StringComparison.OrdinalIgnoreCase)
                        || w.Text.Contains(value, StringComparison.OrdinalIgnoreCase)));
                }

                if (overlapping.Count > 0)
                {
                    left = overlapping.Min(w => w.Left);
                    top = overlapping.Min(w => w.Top);
                    right = overlapping.Max(w => w.Right);
                    bottom = overlapping.Max(w => w.Bottom);
                }
            }

            return new OcrMatch
            {
                Value = value,
                Index = index,
                Left = left,
                Top = top,
                Right = right,
                Bottom = bottom
            };
        }
    }
}
