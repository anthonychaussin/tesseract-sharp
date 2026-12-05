namespace tesseract_sharp.Core
{
    /// <summary>
    /// Merges dual-pass OCR word lists by spatial overlap (IoU) and confidence.
    /// </summary>
    public static class OcrConsensus
    {
        private const float MinOverlap = 0.3f;

        /// <summary>
        /// Merges two recognition passes into a single word list.
        /// </summary>
        public static OcrResult Merge(OcrResult primary, OcrResult secondary)
        {
            ArgumentNullException.ThrowIfNull(primary);
            ArgumentNullException.ThrowIfNull(secondary);

            if (primary.Words is null || primary.Words.Count == 0)
                return secondary.Words is { Count: > 0 } ? secondary : primary;
            if (secondary.Words is null || secondary.Words.Count == 0)
                return primary;

            IReadOnlyList<OcrWord> aWords = primary.Words;
            IReadOnlyList<OcrWord> bWords = secondary.Words;
            var merged = OcrListPool.RentWords(aWords.Count + bWords.Count);
            Span<bool> usedSecondary = bWords.Count <= 512
                ? stackalloc bool[bWords.Count]
                : new bool[bWords.Count];
            usedSecondary.Clear();

            OcrWord a = aWords[0];
            OcrWord b;
            int bestIdx = -1;
            float bestOverlap = 0f;
            float score = 0f;
            int bi;

            for (int ai = 0; ai < aWords.Count; ai++)
            {
                a = aWords[ai];
                bestIdx = -1;
                bestOverlap = 0f;

                for (bi = 0; bi < bWords.Count; bi++)
                {
                    if (usedSecondary[bi])
                        continue;

                    score = IoU(a, bWords[bi]);
                    if (score > bestOverlap)
                    {
                        bestOverlap = score;
                        bestIdx = bi;
                    }
                }

                if (bestIdx >= 0 && bestOverlap >= MinOverlap)
                {
                    usedSecondary[bestIdx] = true;
                    b = bWords[bestIdx];
                    merged.Add(a.Confidence >= b.Confidence ? a : b);
                }
                else
                {
                    merged.Add(a);
                }
            }

            for (bi = 0; bi < bWords.Count; bi++)
            {
                if (!usedSecondary[bi])
                    merged.Add(bWords[bi]);
            }

            merged.Sort(static (x, y) =>
            {
                int cy = ((x.Top + x.Bottom) / 2).CompareTo((y.Top + y.Bottom) / 2);
                return cy != 0 ? cy : x.Left.CompareTo(y.Left);
            });

            return new OcrResult
            {
                Text = OcrTextMath.JoinWords(merged),
                Confidence = merged.Count == 0 ? primary.Confidence : OcrTextMath.MeanConfidence(merged),
                IsReliable = primary.IsReliable && secondary.IsReliable,
                Words = merged,
                Lines = primary.Lines,
                Paragraphs = primary.Paragraphs,
                Blocks = primary.Blocks
            };
        }

        private static float IoU(OcrWord a, OcrWord b)
        {
            int inter = Math.Max(0, Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left))
                        * Math.Max(0, Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top));
            if (inter == 0)
                return 0f;

            int union = Math.Max(0, a.Right - a.Left) * Math.Max(0, a.Bottom - a.Top)
                        + Math.Max(0, b.Right - b.Left) * Math.Max(0, b.Bottom - b.Top)
                        - inter;
            return union <= 0 ? 0f : (float)inter / union;
        }
    }
}
