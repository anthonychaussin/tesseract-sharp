using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Builds audit trail metadata for OCR runs.
    /// </summary>
    public static class OcrAudit
    {
        /// <summary>
        /// Captures OCR audit information from an image file.
        /// </summary>
        /// <param name="imagePath">The path of the image file.</param>
        /// <param name="options">The OCR processing options.</param>
        /// <param name="nativeVersion">The native OCR engine version.</param>
        /// <returns>The OCR audit information captured from the image.</returns>
        public static OcrAuditInfo Capture(string imagePath, OcrOptions options, string nativeVersion)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
            ArgumentNullException.ThrowIfNull(options);
            return Capture(File.ReadAllBytes(imagePath), options, nativeVersion);
        }

        /// <summary>
        /// Captures audit information for an OCR image.
        /// </summary>
        /// <param name="imageBytes">The image data to hash for audit purposes.</param>
        /// <param name="options">The OCR options to include in the audit record.</param>
        /// <param name="nativeVersion">The native OCR engine version.</param>
        /// <returns>An audit record containing the image hash, OCR options, native version, capture timestamp, and schema
        /// version.</returns>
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