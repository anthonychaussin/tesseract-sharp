namespace tesseract_sharp.Core
{
    /// <summary>
    /// A recognized text line with optional layout metadata.
    /// </summary>
    public sealed class OcrLine
    {
        /// <summary>
        /// Recognized line text.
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
