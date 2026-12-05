using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Token-level text comparison helpers for OCR outputs.
    /// </summary>
    public static class OcrDiff
    {
        private static readonly Regex TokenRegex = new(@"\S+", RegexOptions.Compiled);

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
            var added = new List<string>();
            var removed = new List<string>();
            var shared = new List<string>();

            var bagB = linesB.ToList();
            foreach (string line in linesA)
            {
                int idx = bagB.FindIndex(l => string.Equals(l, line, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    shared.Add(line);
                    bagB.RemoveAt(idx);
                }
                else
                {
                    removed.Add(line);
                }
            }

            added.AddRange(bagB);
            return BuildResult(shared, added, removed);
        }

        private static OcrDiffResult CompareTokens(string textA, string textB)
        {
            var tokensA = Tokenize(textA);
            var tokensB = Tokenize(textB);
            var bagB = tokensB.ToList();
            var shared = new List<string>();
            var removed = new List<string>();

            foreach (string token in tokensA)
            {
                int idx = bagB.FindIndex(t => string.Equals(t, token, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    shared.Add(token);
                    bagB.RemoveAt(idx);
                }
                else
                {
                    removed.Add(token);
                }
            }

            return BuildResult(shared, bagB, removed);
        }

        private static OcrDiffResult BuildResult(IReadOnlyList<string> shared, IReadOnlyList<string> added, IReadOnlyList<string> removed)
        {
            int union = shared.Count + added.Count + removed.Count;
            float similarity = union == 0 ? 1f : (2f * shared.Count) / (2f * shared.Count + added.Count + removed.Count);
            return new OcrDiffResult
            {
                Similarity = similarity,
                Added = added.ToList(),
                Removed = removed.ToList(),
                Shared = shared.ToList()
            };
        }

        private static string Normalize(string text)
            => Regex.Replace(text.Trim(), @"\s+", " ");

        private static List<string> Tokenize(string text)
            => TokenRegex.Matches(text).Select(m => m.Value).ToList();

        private static string[] SplitLines(string text)
            => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
