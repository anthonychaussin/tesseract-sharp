namespace tesseract_sharp.Core
{
    /// <summary>
    /// Audit metadata captured alongside an OCR run for traceability and compliance.
    /// </summary>
    public sealed class OcrAuditInfo
    {
        /// <summary>
        /// Hex-encoded SHA-256 hash of the source image bytes.
        /// </summary>
        public required string ImageSha256 { get; init; }

        /// <summary>
        /// Native Tesseract version string reported by the runtime.
        /// </summary>
        public required string NativeVersion { get; init; }

        /// <summary>
        /// JSON snapshot of the relevant <see cref="OcrOptions"/> used for the run.
        /// </summary>
        public required string OptionsJson { get; init; }

        /// <summary>
        /// UTC timestamp when the audit record was created.
        /// </summary>
        public required DateTimeOffset TimestampUtc { get; init; }

        /// <summary>
        /// Audit schema version for forward compatibility.
        /// </summary>
        public int SchemaVersion { get; init; } = 1;
    }
}
