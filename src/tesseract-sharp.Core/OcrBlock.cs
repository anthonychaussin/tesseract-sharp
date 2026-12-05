namespace tesseract_sharp.Core
{
    /// <summary>
    /// A recognized text / layout block with optional layout metadata.
    /// </summary>
    public sealed class OcrBlock
    {
        /// <summary>
        /// Recognized block text.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Confidence score (0-100) when available.
        /// </summary>
        public float Confidence { get; init; }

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
