namespace tesseract_sharp.Core
{
    /// <summary>
    /// Outcome of a PII redaction pass over OCR text.
    /// </summary>
    public sealed class OcrPiiRedaction
    {
        /// <summary>
        /// Text after masking matched PII spans.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Individual matches that were masked, in discovery order.
        /// </summary>
        public required IReadOnlyList<OcrPiiMatch> Matches { get; init; }
    }
}
