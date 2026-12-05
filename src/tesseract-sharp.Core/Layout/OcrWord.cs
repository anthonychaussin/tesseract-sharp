namespace tesseract_sharp.Core
{
    /// <summary>
    /// A single recognized word with optional layout and font metadata.
    /// </summary>
    public sealed class OcrWord
    {
        /// <summary>
        /// Recognized word text.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Confidence score for this word (0-100) when available.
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

        /// <summary>
        /// Estimated font attributes when font estimation is enabled.
        /// </summary>
        public OcrFontAttributes? FontAttributes { get; init; }
    }
}
