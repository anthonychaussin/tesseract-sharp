using System.Security.Cryptography;
using System.Text.Json;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Builds audit-trail metadata for OCR runs (image hash, options, native version).
    /// </summary>
    public static class OcrAudit
    {
        /// <summary>
        /// Captures audit information from an image file on disk.
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="options">OCR options used (or about to be used) for recognition.</param>
        /// <param name="nativeVersion">Native Tesseract version string.</param>
        /// <returns>An immutable audit record.</returns>
        public static OcrAuditInfo Capture(string imagePath, OcrOptions options, string nativeVersion)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
            ArgumentNullException.ThrowIfNull(options);
            return Capture(File.ReadAllBytes(imagePath), options, nativeVersion);
        }

        /// <summary>
        /// Captures audit information from in-memory image bytes.
        /// </summary>
        /// <param name="imageBytes">Raw image payload used to compute the SHA-256 digest.</param>
        /// <param name="options">OCR options snapshot.</param>
        /// <param name="nativeVersion">Native Tesseract version string.</param>
        /// <returns>An immutable audit record.</returns>
        public static OcrAuditInfo Capture(byte[] imageBytes, OcrOptions options, string nativeVersion)
        {
            ArgumentNullException.ThrowIfNull(imageBytes);
            ArgumentNullException.ThrowIfNull(options);

            return new OcrAuditInfo
            {
                ImageSha256 = Convert.ToHexString(SHA256.HashData(imageBytes)),
                NativeVersion = nativeVersion ?? string.Empty,
                OptionsJson = JsonSerializer.Serialize(new
                {
                    options.Language,
                    options.PageSegMode,
                    options.EngineMode,
                    options.AutoColumns,
                    options.AutoLanguage,
                    options.ApplyTextCorrection,
                    ConsensusMode = options.ConsensusMode.ToString()
                }),
                TimestampUtc = DateTimeOffset.UtcNow,
                SchemaVersion = 1
            };
        }
    }
}
