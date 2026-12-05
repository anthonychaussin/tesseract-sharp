namespace tesseract_sharp.Core
{
    /// <summary>
    /// Result of heuristic key/value form extraction from an OCR result.
    /// </summary>
    public sealed class OcrFormResult
    {
        /// <summary>
        /// Extracted label/value fields, in discovery order.
        /// </summary>
        public required IReadOnlyList<OcrKeyValue> Fields { get; init; }

        /// <summary>
        /// Original OCR result used as the extraction source, when available.
        /// </summary>
        public OcrResult? Source { get; init; }
    }
}
