namespace tesseract_sharp.Core
{
    /// <summary>
    /// Result of document classification from OCR text / extractors.
    /// </summary>
    public sealed class OcrClassification
    {
        /// <summary>
        /// Predicted document kind.
        /// </summary>
        public OcrDocumentKind Kind { get; init; }

        /// <summary>
        /// Confidence in [0, 1].
        /// </summary>
        public float Confidence { get; init; }

        /// <summary>
        /// Signals that contributed to the classification.
        /// </summary>
        public IReadOnlyList<string> Signals { get; init; } = Array.Empty<string>();
    }
}
