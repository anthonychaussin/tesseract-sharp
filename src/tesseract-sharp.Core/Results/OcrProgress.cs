namespace tesseract_sharp.Core
{
    /// <summary>
    /// Progress report emitted during OCR recognition.
    /// </summary>
    public sealed class OcrProgress
    {
        /// <summary>
        /// Estimated completion percentage (0-100).
        /// </summary>
        public int Percent { get; init; }

        /// <summary>
        /// Zero-based page index when processing multi-page documents.
        /// </summary>
        public int Page { get; init; }

        /// <summary>
        /// Optional human-readable status message.
        /// </summary>
        public string? Message { get; init; }
    }
}
