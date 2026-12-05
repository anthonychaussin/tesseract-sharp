using System.Buffers;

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

            int count = words.Count;
            OcrWord[] sorted = ArrayPool<OcrWord>.Shared.Rent(count);
            int[] heights = ArrayPool<int>.Shared.Rent(count);
            try
            {
                OcrWord w = words[0];
                for (int i = 0; i < count; i++)
                {
                    w = words[i];
                    sorted[i] = w;
                    heights[i] = Math.Max(1, w.Bottom - w.Top);
                }

                heights.AsSpan(0, count).Sort();
                double medianHeight = MedianSorted(heights.AsSpan(0, count));
                double tolerance = Math.Max(2.0, medianHeight * toleranceFactor);

                sorted.AsSpan(0, count).Sort(static (a, b) =>
                {
                    int cy = MidY(a).CompareTo(MidY(b));
                    return cy != 0 ? cy : MidX(a).CompareTo(MidX(b));
                });

                var rows = new List<List<OcrWord>>(Math.Max(4, count / 4));
                OcrWord word = sorted[0];
                List<OcrWord> lastRow;
                double rowMidY;
                for (int i = 0; i < count; i++)
                {
                    word = sorted[i];
                    if (rows.Count == 0)
                    {
                        rows.Add(new List<OcrWord>(8) { word });
                        continue;
                    }

                    lastRow = rows[^1];
                    rowMidY = MeanMidY(lastRow);
                    if (Math.Abs(MidY(word) - rowMidY) <= tolerance)
                        lastRow.Add(word);
                    else
                        rows.Add(new List<OcrWord>(8) { word });
                }

                double[] midXs = ArrayPool<double>.Shared.Rent(count);
                double[] centersBuf = ArrayPool<double>.Shared.Rent(count);
                int[] centerCounts = ArrayPool<int>.Shared.Rent(count);
                try
                {
                    for (int i = 0; i < count; i++)
                        midXs[i] = MidX(sorted[i]);
                    midXs.AsSpan(0, count).Sort();
                    int columnCount = Cluster1D(midXs.AsSpan(0, count), tolerance * 1.5, centersBuf, centerCounts);
                    ReadOnlySpan<double> centers = centersBuf.AsSpan(0, columnCount);

                    var cells = new List<OcrTableCell>(count);
                    var bucketWords = new List<OcrWord>?[columnCount];
                    List<OcrWord> row;
                    List<OcrWord>? group;
                    int col;
                    int left, top, right, bottom;
                    int g;

                    for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                    {
                        row = rows[rowIndex];
                        row.Sort(static (a, b) => MidX(a).CompareTo(MidX(b)));

                        Array.Clear(bucketWords, 0, bucketWords.Length);
                        for (int i = 0; i < row.Count; i++)
                        {
                            word = row[i];
                            col = NearestIndex(centers, MidX(word));
                            bucketWords[col] ??= new List<OcrWord>(4);
                            bucketWords[col]!.Add(word);
                        }

                        for (col = 0; col < bucketWords.Length; col++)
                        {
                            group = bucketWords[col];
                            if (group is null || group.Count == 0)
                                continue;

                            left = group[0].Left;
                            top = group[0].Top;
                            right = group[0].Right;
                            bottom = group[0].Bottom;
                            for (g = 1; g < group.Count; g++)
                            {
                                w = group[g];
                                if (w.Left < left) left = w.Left;
                                if (w.Top < top) top = w.Top;
                                if (w.Right > right) right = w.Right;
                                if (w.Bottom > bottom) bottom = w.Bottom;
                            }

                            cells.Add(new OcrTableCell
                            {
                                Row = rowIndex,
                                Column = col,
                                Text = OcrTextMath.JoinWords(group),
                                Left = left,
                                Top = top,
                                Right = right,
                                Bottom = bottom
                            });
                        }
                    }

                    return new OcrTable
                    {
                        RowCount = rows.Count,
                        ColumnCount = columnCount,
                        Cells = cells
                    };
                }
                finally
                {
                    ArrayPool<double>.Shared.Return(midXs);
                    ArrayPool<double>.Shared.Return(centersBuf);
                    ArrayPool<int>.Shared.Return(centerCounts);
                }
            }
            finally
            {
                ArrayPool<OcrWord>.Shared.Return(sorted, clearArray: true);
                ArrayPool<int>.Shared.Return(heights);
            }
        }

        private static int Cluster1D(ReadOnlySpan<double> sortedValues, double tolerance, Span<double> centers, Span<int> counts)
        {
            int centerCount = 0;
            double value;
            int idx;
            for (int i = 0; i < sortedValues.Length; i++)
            {
                value = sortedValues[i];
                if (centerCount == 0 || Math.Abs(centers[centerCount - 1] - value) > tolerance)
                {
                    centers[centerCount] = value;
                    counts[centerCount] = 1;
                    centerCount++;
                }
                else
                {
                    idx = centerCount - 1;
                    centers[idx] = ((centers[idx] * counts[idx]) + value) / (counts[idx] + 1);
                    counts[idx]++;
                }
            }

            return centerCount;
        }

        private static int NearestIndex(ReadOnlySpan<double> centers, double value)
        {
            int best = 0;
            double bestDist = Math.Abs(centers[0] - value);
            double dist;
            for (int i = 1; i < centers.Length; i++)
            {
                dist = Math.Abs(centers[i] - value);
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

        private static double MeanMidY(List<OcrWord> row)
        {
            double sum = 0;
            for (int i = 0; i < row.Count; i++)
                sum += MidY(row[i]);
            return sum / row.Count;
        }

        private static double MedianSorted(ReadOnlySpan<int> sorted)
        {
            if (sorted.Length == 0)
                return 1;
            int mid = sorted.Length / 2;
            return sorted.Length % 2 == 0
                ? (sorted[mid - 1] + sorted[mid]) / 2.0
                : sorted[mid];
        }
    }
}
