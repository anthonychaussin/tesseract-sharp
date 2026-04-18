namespace tesseract_sharp.Core
{
    /// <summary>
    /// OCR recognition result.
    /// </summary>
    public sealed class OcrResult
    {
        /// <summary>
        /// Recognized text.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Mean confidence score (0-100) when available.
        /// </summary>
        public float? Confidence { get; init; }
    }
}
