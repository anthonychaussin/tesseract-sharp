namespace tesseract_sharp.Core
{
    /// <summary>
    /// Audit metadata captured alongside an OCR result.
    /// </summary>
    public sealed class OcrAuditInfo
    {
        public required string ImageSha256 { get; init; }
        public required string NativeVersion { get; init; }
        public required string OptionsJson { get; init; }
        public required DateTimeOffset TimestampUtc { get; init; }
        public int SchemaVersion { get; init; } = 1;
    }
}