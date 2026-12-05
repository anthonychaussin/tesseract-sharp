namespace tesseract_sharp.Core
{
    /// <summary>
    /// Merges freshly OCR'd ROI results into a previous page result.
    /// </summary>
    public static class OcrIncremental
    {
        public static OcrResult Merge(OcrResult? previous, IReadOnlyList<OcrResult> regionResults, IReadOnlyList<OcrRect> regions)
        {
            ArgumentNullException.ThrowIfNull(regionResults);
            ArgumentNullException.ThrowIfNull(regions);
            if (regionResults.Count != regions.Count)
                throw new ArgumentException("regionResults and regions length mismatch.");

            var words = previous?.Words?.ToList() ?? new List<OcrWord>();
            for (int i = 0; i < regions.Count; i++)
            {
                OcrRect region = regions[i];
                words.RemoveAll(w => Intersects(w, region));
                if (regionResults[i].Words is { Count: > 0 } rw)
                    words.AddRange(rw);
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

            words.Sort((a, b) =>
            {
                int cy = ((a.Top + a.Bottom) / 2).CompareTo((b.Top + b.Bottom) / 2);
                return cy != 0 ? cy : a.Left.CompareTo(b.Left);
            });

            return new OcrResult
            {
                Text = string.Join(' ', words.Select(w => w.Text)),
                Confidence = words.Count == 0 ? previous?.Confidence : words.Average(w => w.Confidence),
                IsReliable = previous?.IsReliable ?? true,
                Words = words
            };
        }

        private static bool Intersects(OcrWord w, OcrRect r)
        {
            return w.Left < r.Left + r.Width
                && w.Right > r.Left
                && w.Top < r.Top + r.Height
                && w.Bottom > r.Top;
        }
    }
}