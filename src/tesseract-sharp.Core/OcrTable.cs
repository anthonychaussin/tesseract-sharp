namespace tesseract_sharp.Core
{
    /// <summary>
    /// Heuristic table reconstructed from word bounding boxes.
    /// </summary>
    public sealed class OcrTable
    {
        /// <summary>
        /// Number of detected rows.
        /// </summary>
        public int RowCount { get; init; }

        /// <summary>
        /// Number of detected columns.
        /// </summary>
        public int ColumnCount { get; init; }

        /// <summary>
        /// Flattened list of cells.
        /// </summary>
        public required IReadOnlyList<OcrTableCell> Cells { get; init; }

        /// <summary>
        /// Returns cell text at the given row/column, or empty when missing.
        /// </summary>
        public string GetText(int row, int column)
        {
            foreach (OcrTableCell cell in Cells)
            {
                if (cell.Row == row && cell.Column == column)
                    return cell.Text;
            }

            return string.Empty;
        }
    }
}
