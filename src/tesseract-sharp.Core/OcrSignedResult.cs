namespace tesseract_sharp.Core
{
    /// <summary>
    /// HMAC-signed OCR payload for integrity checks.
    /// </summary>
    public sealed class OcrSignedResult
    {
        public required string PayloadJson { get; init; }
        public required string SignatureHex { get; init; }
        public required OcrAuditInfo? Audit { get; init; }
    }
}