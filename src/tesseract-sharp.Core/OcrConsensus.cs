namespace tesseract_sharp.Core
{
    /// <summary>
    /// Merges dual-pass OCR word lists by spatial overlap and confidence.
    /// </summary>
    public static class OcrConsensus
    {
        public static OcrResult Merge(OcrResult primary, OcrResult secondary)
        {
            ArgumentNullException.ThrowIfNull(primary);
            ArgumentNullException.ThrowIfNull(secondary);

            if (primary.Words is null || primary.Words.Count == 0)
                return secondary.Words is { Count: > 0 } ? secondary : primary;
            if (secondary.Words is null || secondary.Words.Count == 0)
                return primary;

            var merged = new List<OcrWord>();
            var usedSecondary = new HashSet<int>();

            foreach (OcrWord a in primary.Words)
            {
                int bestIdx = -1;
                float bestOverlap = 0f;
                for (int i = 0; i < secondary.Words.Count; i++)
                {
                    if (usedSecondary.Contains(i))
                        continue;
                    float overlap = IoU(a, secondary.Words[i]);
                    if (overlap > bestOverlap)
                    {
                        bestOverlap = overlap;
                        bestIdx = i;
                    }
                }

                if (bestIdx >= 0 && bestOverlap >= 0.3f)
                {
                    usedSecondary.Add(bestIdx);
                    OcrWord b = secondary.Words[bestIdx];
                    merged.Add(a.Confidence >= b.Confidence ? a : b);
                }
                else
                {
                    merged.Add(a);
                }
            }

            for (int i = 0; i < secondary.Words.Count; i++)
            {
                if (!usedSecondary.Contains(i))
                    merged.Add(secondary.Words[i]);
            }

            merged.Sort((x, y) =>
            {
                int cy = ((x.Top + x.Bottom) / 2).CompareTo((y.Top + y.Bottom) / 2);
                return cy != 0 ? cy : x.Left.CompareTo(y.Left);
            });

            string text = string.Join(' ', merged.Select(w => w.Text));
            float? confidence = merged.Count == 0 ? primary.Confidence : merged.Average(w => w.Confidence);

            return new OcrResult
            {
                Text = text,
                Confidence = confidence,
                IsReliable = primary.IsReliable && secondary.IsReliable,
                Words = merged,
                Lines = primary.Lines,
                Paragraphs = primary.Paragraphs,
                Blocks = primary.Blocks
            };
        }

        private static float IoU(OcrWord a, OcrWord b)
        {
            int x1 = Math.Max(a.Left, b.Left);
            int y1 = Math.Max(a.Top, b.Top);
            int x2 = Math.Min(a.Right, b.Right);
            int y2 = Math.Min(a.Bottom, b.Bottom);
            int inter = Math.Max(0, x2 - x1) * Math.Max(0, y2 - y1);
            if (inter == 0)
                return 0f;
            int areaA = Math.Max(0, a.Right - a.Left) * Math.Max(0, a.Bottom - a.Top);
            int areaB = Math.Max(0, b.Right - b.Left) * Math.Max(0, b.Bottom - b.Top);
            int union = areaA + areaB - inter;
            return union <= 0 ? 0f : (float)inter / union;
        }
    }
}