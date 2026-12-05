using System.Buffers;
using System.Text;
using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Token-level text comparison helpers for OCR outputs.
    /// </summary>
    public static partial class OcrDiff
    {
        private static readonly SearchValues<char> Whitespace = SearchValues.Create(" \t\r\n\f\v");

        [GeneratedRegex(@"\S+", RegexOptions.CultureInvariant)]
        private static partial Regex TokenRegex();

        /// <summary>
        /// Compares two texts and returns added/removed tokens plus similarity.
        /// </summary>
        public static OcrDiffResult Compare(string textA, string textB, bool alignByLines = false)
        {
            ArgumentNullException.ThrowIfNull(textA);
            ArgumentNullException.ThrowIfNull(textB);

            if (alignByLines)
                return CompareLines(textA, textB);

            return CompareTokens(Normalize(textA), Normalize(textB));
        }

        private static OcrDiffResult CompareLines(string textA, string textB)
        {
            string[] linesA = SplitLines(textA);
            string[] linesB = SplitLines(textB);
            var added = new List<string>(linesB.Length);
            var removed = new List<string>(linesA.Length);
            var shared = new List<string>(Math.Min(linesA.Length, linesB.Length));

            Span<bool> usedB = linesB.Length <= 256
                ? stackalloc bool[linesB.Length]
                : new bool[linesB.Length];
            usedB.Clear();

            string line = string.Empty;
            int idx = -1;
            int j;
            for (int i = 0; i < linesA.Length; i++)
            {
                line = linesA[i];
                idx = -1;
                for (j = 0; j < linesB.Length; j++)
                {
                    if (usedB[j])
                        continue;
                    if (string.Equals(linesB[j], line, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = j;
                        break;
                    }
                }

                if (idx >= 0)
                {
                    usedB[idx] = true;
                    shared.Add(line);
                }
                else
                {
                    removed.Add(line);
                }
            }

            for (j = 0; j < linesB.Length; j++)
            {
                if (!usedB[j])
                    added.Add(linesB[j]);
            }

            return BuildResult(shared, added, removed);
        }

        private static OcrDiffResult CompareTokens(string textA, string textB)
        {
            List<string> tokensA = Tokenize(textA);
            List<string> tokensB = Tokenize(textB);
            var shared = new List<string>(Math.Min(tokensA.Count, tokensB.Count));
            var removed = new List<string>(tokensA.Count);
            var added = new List<string>(tokensB.Count);

            Span<bool> usedB = tokensB.Count <= 256
                ? stackalloc bool[tokensB.Count]
                : new bool[tokensB.Count];
            usedB.Clear();

            string token = string.Empty;
            int idx = -1;
            int j;
            for (int i = 0; i < tokensA.Count; i++)
            {
                token = tokensA[i];
                idx = -1;
                for (j = 0; j < tokensB.Count; j++)
                {
                    if (usedB[j])
                        continue;
                    if (string.Equals(tokensB[j], token, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = j;
                        break;
                    }
                }

                if (idx >= 0)
                {
                    usedB[idx] = true;
                    shared.Add(token);
                }
                else
                {
                    removed.Add(token);
                }
            }

            for (j = 0; j < tokensB.Count; j++)
            {
                if (!usedB[j])
                    added.Add(tokensB[j]);
            }

            return BuildResult(shared, added, removed);
        }

        private static OcrDiffResult BuildResult(IReadOnlyList<string> shared, IReadOnlyList<string> added, IReadOnlyList<string> removed)
        {
            return new OcrDiffResult
            {
                Similarity = (shared.Count + added.Count + removed.Count) == 0
                    ? 1f
                    : (2f * shared.Count) / (2f * shared.Count + added.Count + removed.Count),
                Added = added,
                Removed = removed,
                Shared = shared
            };
        }

        private static string Normalize(string text)
        {
            ReadOnlySpan<char> span = text.AsSpan().Trim();
            if (span.IsEmpty)
                return string.Empty;

            if (span.IndexOfAny(Whitespace) < 0)
                return span.ToString();

            var sb = new StringBuilder(span.Length);
            bool pendingSpace = false;
            char ch;
            for (int i = 0; i < span.Length; i++)
            {
                ch = span[i];
                if (char.IsWhiteSpace(ch))
                {
                    pendingSpace = sb.Length > 0;
                    continue;
                }

                if (pendingSpace)
                {
                    sb.Append(' ');
                    pendingSpace = false;
                }

                sb.Append(ch);
            }

            return sb.ToString();
        }

        private static List<string> Tokenize(string text)
        {
            MatchCollection matches = TokenRegex().Matches(text);
            var tokens = new List<string>(matches.Count);
            foreach (Match m in matches)
            {
                if (m.Success)
                    tokens.Add(m.Value);
            }

            return tokens;
        }

        private static string[] SplitLines(string text)
            => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
