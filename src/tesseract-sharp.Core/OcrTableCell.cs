namespace tesseract_sharp.Core
{
    /// <summary>
    /// A single cell in a heuristically reconstructed table.
    /// </summary>
    public sealed class OcrTableCell
    {
        /// <summary>
        /// Zero-based row index.
        /// </summary>
        public int Row { get; init; }

        /// <summary>
        /// Zero-based column index.
        /// </summary>
        public int Column { get; init; }

        /// <summary>
        /// Cell text.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Bounding box left coordinate in image pixels.
        /// </summary>
        public int Left { get; init; }

        /// <summary>
        /// Bounding box top coordinate in image pixels.
        /// </summary>
        public int Top { get; init; }

        /// <summary>
        /// Bounding box right coordinate in image pixels.
        /// </summary>
        public int Right { get; init; }

        /// <summary>
        /// Bounding box bottom coordinate in image pixels.
        /// </summary>
        public int Bottom { get; init; }
    }
}
