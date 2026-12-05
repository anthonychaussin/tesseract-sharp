namespace tesseract_sharp.Core
{
    /// <summary>
    /// A text match found in OCR output.
    /// </summary>
    public sealed class OcrMatch
    {
        /// <summary>
        /// Matched text value.
        /// </summary>
        public required string Value { get; init; }

        /// <summary>
        /// Zero-based character index in the full OCR text when available; otherwise -1.
        /// </summary>
        public int Index { get; init; } = -1;

        /// <summary>
        /// Bounding box left when word-level layout is available.
        /// </summary>
        public int? Left { get; init; }

        /// <summary>
        /// Bounding box top when word-level layout is available.
        /// </summary>
        public int? Top { get; init; }

        /// <summary>
        /// Bounding box right when word-level layout is available.
        /// </summary>
        public int? Right { get; init; }

        /// <summary>
        /// Bounding box bottom when word-level layout is available.
        /// </summary>
        public int? Bottom { get; init; }
    }
}
