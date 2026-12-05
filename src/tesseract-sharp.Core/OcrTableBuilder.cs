namespace tesseract_sharp.Core
{
    /// <summary>
    /// Heuristic reconstruction of a table from word bounding boxes.
    /// </summary>
    public static class OcrTableBuilder
    {
        /// <summary>
        /// Clusters words into rows (by Y) and columns (by X) using a tolerance
        /// relative to the median word height.
        /// </summary>
        /// <param name="words">Recognized words with bounding boxes.</param>
        /// <param name="toleranceFactor">
        /// Multiplier applied to the median word height for clustering tolerance (default 0.6).
        /// </param>
        /// <returns>A reconstructed table, or an empty table when there are no words.</returns>
        public static OcrTable Build(IReadOnlyList<OcrWord> words, double toleranceFactor = 0.6)
        {
            ArgumentNullException.ThrowIfNull(words);

            if (words.Count == 0)
            {
                return new OcrTable
                {
                    RowCount = 0,
                    ColumnCount = 0,
                    Cells = Array.Empty<OcrTableCell>()
                };
            }

            double medianHeight = Median(words.Select(w => Math.Max(1, w.Bottom - w.Top)));
            double tolerance = Math.Max(2.0, medianHeight * toleranceFactor);

            var sorted = words
                .OrderBy(w => MidY(w))
                .ThenBy(w => MidX(w))
                .ToList();

            var rows = new List<List<OcrWord>>();
            foreach (OcrWord word in sorted)
            {
                if (rows.Count == 0)
                {
                    rows.Add(new List<OcrWord> { word });
                    continue;
                }

                List<OcrWord> lastRow = rows[^1];
                double rowMidY = lastRow.Average(MidY);
                if (Math.Abs(MidY(word) - rowMidY) <= tolerance)
                    lastRow.Add(word);
                else
                    rows.Add(new List<OcrWord> { word });
            }

            var allMidX = sorted.Select(MidX).OrderBy(x => x).ToList();
            List<double> columnCenters = Cluster1D(allMidX, tolerance * 1.5);

            var cells = new List<OcrTableCell>();
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                var buckets = new Dictionary<int, List<OcrWord>>();
                foreach (OcrWord word in rows[rowIndex].OrderBy(MidX))
                {
                    int col = NearestIndex(columnCenters, MidX(word));
                    if (!buckets.TryGetValue(col, out List<OcrWord>? list))
                    {
                        list = new List<OcrWord>();
                        buckets[col] = list;
                    }

                    list.Add(word);
                }

                foreach ((int col, List<OcrWord> group) in buckets.OrderBy(kv => kv.Key))
                {
                    string text = string.Join(' ', group.Select(w => w.Text));
                    cells.Add(new OcrTableCell
                    {
                        Row = rowIndex,
                        Column = col,
                        Text = text,
                        Left = group.Min(w => w.Left),
                        Top = group.Min(w => w.Top),
                        Right = group.Max(w => w.Right),
                        Bottom = group.Max(w => w.Bottom)
                    });
                }
            }

            return new OcrTable
            {
                RowCount = rows.Count,
                ColumnCount = columnCenters.Count,
                Cells = cells
            };
        }

        private static List<double> Cluster1D(IReadOnlyList<double> sortedValues, double tolerance)
        {
            var centers = new List<double>();
            var counts = new List<int>();

            foreach (double value in sortedValues)
            {
                if (centers.Count == 0 || Math.Abs(centers[^1] - value) > tolerance)
                {
                    centers.Add(value);
                    counts.Add(1);
                }
                else
                {
                    int i = centers.Count - 1;
                    centers[i] = ((centers[i] * counts[i]) + value) / (counts[i] + 1);
                    counts[i]++;
                }
            }

            return centers;
        }

        private static int NearestIndex(IReadOnlyList<double> centers, double value)
        {
            int best = 0;
            double bestDist = Math.Abs(centers[0] - value);
            for (int i = 1; i < centers.Count; i++)
            {
                double dist = Math.Abs(centers[i] - value);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = i;
                }
            }

            return best;
        }

        private static double MidX(OcrWord w) => (w.Left + w.Right) / 2.0;

        private static double MidY(OcrWord w) => (w.Top + w.Bottom) / 2.0;

        private static double Median(IEnumerable<int> values)
        {
            int[] arr = values.OrderBy(v => v).ToArray();
            if (arr.Length == 0)
                return 1;

            int mid = arr.Length / 2;
            return arr.Length % 2 == 0
                ? (arr[mid - 1] + arr[mid]) / 2.0
                : arr[mid];
        }
    }
}
