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

            var matches = new List<OcrMatch>(8);
            int start = 0;
            int index;
            while (start <= text.Length - needle.Length)
            {
                index = text.IndexOf(needle, start, comparison);
                if (index < 0)
                    break;

                matches.Add(CreateMatch(text, index, needle.Length, words));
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

            var matches = new List<OcrMatch>(8);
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
            string value = text.AsSpan(index, length).ToString();
            int? left = null, top = null, right = null, bottom = null;

            if (words is { Count: > 0 })
            {
                int cursor = 0;
                int matchEnd = index + length;
                bool any = false;
                int minL = int.MaxValue, minT = int.MaxValue, maxR = int.MinValue, maxB = int.MinValue;
                OcrWord word;
                int wordStart;
                int wordEnd;

                for (int i = 0; i < words.Count; i++)
                {
                    word = words[i];
                    wordStart = cursor;
                    wordEnd = cursor + word.Text.Length;

                    if (wordEnd > index && wordStart < matchEnd)
                    {
                        any = true;
                        if (word.Left < minL) minL = word.Left;
                        if (word.Top < minT) minT = word.Top;
                        if (word.Right > maxR) maxR = word.Right;
                        if (word.Bottom > maxB) maxB = word.Bottom;
                    }

                    cursor = wordEnd;
                    if (i < words.Count - 1)
                        cursor++;

                    if (cursor >= matchEnd && any)
                        break;
                }

                if (!any)
                {
                    ReadOnlySpan<char> valueSpan = value.AsSpan();
                    for (int i = 0; i < words.Count; i++)
                    {
                        word = words[i];
                        if (valueSpan.IndexOf(word.Text.AsSpan(), StringComparison.OrdinalIgnoreCase) < 0
                            && word.Text.AsSpan().IndexOf(valueSpan, StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        any = true;
                        if (word.Left < minL) minL = word.Left;
                        if (word.Top < minT) minT = word.Top;
                        if (word.Right > maxR) maxR = word.Right;
                        if (word.Bottom > maxB) maxB = word.Bottom;
                    }
                }

                if (any)
                {
                    left = minL;
                    top = minT;
                    right = maxR;
                    bottom = maxB;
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
