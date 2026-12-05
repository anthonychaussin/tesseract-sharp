namespace tesseract_sharp.Core
{
    /// <summary>
    /// A single personally identifiable information (PII) match found in OCR text.
    /// </summary>
    public sealed class OcrPiiMatch
    {
        /// <summary>
        /// Match category (for example <c>email</c>, <c>phone</c>, <c>iban</c>, <c>siret</c>).
        /// </summary>
        public required string Kind { get; init; }

        /// <summary>
        /// Original matched substring before masking.
        /// </summary>
        public required string Value { get; init; }

        /// <summary>
        /// Zero-based start index of the match in the source text.
        /// </summary>
        public int Index { get; init; }

        /// <summary>
        /// Length of the matched substring.
        /// </summary>
        public int Length { get; init; }
    }
}
