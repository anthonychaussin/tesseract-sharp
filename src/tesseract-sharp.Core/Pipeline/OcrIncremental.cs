namespace tesseract_sharp.Core
{
    /// <summary>
    /// Merges freshly OCR'd ROI results into a previous page result for incremental recognition.
    /// </summary>
    public static class OcrIncremental
    {
        /// <summary>
        /// Replaces words intersecting dirty regions with newly recognized ROI results.
        /// </summary>
        public static OcrResult Merge(
            OcrResult? previous,
            IReadOnlyList<OcrResult> regionResults,
            IReadOnlyList<OcrRect> regions)
        {
            ArgumentNullException.ThrowIfNull(regionResults);
            ArgumentNullException.ThrowIfNull(regions);
            if (regionResults.Count != regions.Count)
                throw new ArgumentException("regionResults and regions length mismatch.");

            int capacity = previous?.Words?.Count ?? 0;
            for (int i = 0; i < regionResults.Count; i++)
                capacity += regionResults[i].Words?.Count ?? 1;

            var words = OcrListPool.RentWords(Math.Max(16, capacity));
            if (previous?.Words is { Count: > 0 } prev)
            {
                for (int i = 0; i < prev.Count; i++)
                    words.Add(prev[i]);
            }

            OcrRect region;
            IReadOnlyList<OcrWord>? rw;
            int w;
            int j;
            for (int i = 0; i < regions.Count; i++)
            {
                region = regions[i];
                for (w = words.Count - 1; w >= 0; w--)
                {
                    if (Intersects(words[w], region))
                        words.RemoveAt(w);
                }

                rw = regionResults[i].Words;
                if (rw is { Count: > 0 })
                {
                    for (j = 0; j < rw.Count; j++)
                        words.Add(rw[j]);
                }
                else if (!string.IsNullOrWhiteSpace(regionResults[i].Text))
                {
                    words.Add(new OcrWord
                    {
                        Text = regionResults[i].Text.Trim(),
                        Confidence = regionResults[i].Confidence ?? 0,
                        Left = region.Left,
                        Top = region.Top,
                        Right = region.Left + region.Width,
                        Bottom = region.Top + region.Height
                    });
                }
            }

            words.Sort(static (a, b) =>
            {
                int cy = ((a.Top + a.Bottom) / 2).CompareTo((b.Top + b.Bottom) / 2);
                return cy != 0 ? cy : a.Left.CompareTo(b.Left);
            });

            return new OcrResult
            {
                Text = OcrTextMath.JoinWords(words),
                Confidence = words.Count == 0 ? previous?.Confidence : OcrTextMath.MeanConfidence(words),
                IsReliable = previous?.IsReliable ?? true,
                Words = words
            };
        }

        private static bool Intersects(OcrWord w, OcrRect r)
            => w.Left < r.Left + r.Width
               && w.Right > r.Left
               && w.Top < r.Top + r.Height
               && w.Bottom > r.Top;
    }
}
