namespace tesseract_sharp.Core
{
    /// <summary>
    /// HMAC-signed OCR payload used to detect tampering of serialized results.
    /// </summary>
    public sealed class OcrSignedResult
    {
        /// <summary>
        /// Schema v1 JSON payload that was signed.
        /// </summary>
        public required string PayloadJson { get; init; }

        /// <summary>
        /// Hex-encoded HMAC-SHA256 signature of <see cref="PayloadJson"/>.
        /// </summary>
        public required string SignatureHex { get; init; }

        /// <summary>
        /// Optional audit metadata attached at signing time.
        /// </summary>
        public OcrAuditInfo? Audit { get; init; }
    }
}
