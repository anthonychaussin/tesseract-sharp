namespace tesseract_sharp.Core
{
    /// <summary>
    /// Limits accepted OCR inputs before decoding (size, extension, pixel budget).
    /// </summary>
    public sealed class OcrInputPolicy
    {
        /// <summary>
        /// Default safe policy (~50 MB, ~40 Mpx, common raster extensions).
        /// </summary>
        public static OcrInputPolicy Default { get; } = new();

        /// <summary>
        /// Maximum accepted payload size in bytes.
        /// </summary>
        public long MaxBytes { get; init; } = 50L * 1024 * 1024;

        /// <summary>
        /// Maximum accepted width×height product.
        /// </summary>
        public long MaxPixels { get; init; } = 40_000_000;

        /// <summary>
        /// Optional soft timeout hint for callers (not enforced by the decoder itself).
        /// </summary>
        public TimeSpan? Timeout { get; init; }

        /// <summary>
        /// Allowed file extensions (including the leading dot). Empty means unrestricted.
        /// </summary>
        public IReadOnlySet<string> AllowedExtensions { get; init; } =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp", ".webp", ".gif"
            };

        /// <summary>
        /// Validates a file path against extension and size rules.
        /// </summary>
        /// <exception cref="OcrException">Thrown with code <c>InputRejected</c> when the policy rejects the file.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
        public void ValidateFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new OcrException("Image path is required.", "InputRejected");
            if (!File.Exists(path))
                throw new FileNotFoundException("Image file not found.", path);

            string ext = Path.GetExtension(path);
            if (AllowedExtensions.Count > 0 && !AllowedExtensions.Contains(ext))
                throw new OcrException($"File extension '{ext}' is not allowed by input policy.", "InputRejected");

            long length = new FileInfo(path).Length;
            if (length > MaxBytes)
                throw new OcrException($"File size {length} exceeds MaxBytes {MaxBytes}.", "InputRejected");
        }

        /// <summary>
        /// Validates an in-memory payload size.
        /// </summary>
        /// <exception cref="OcrException">Thrown with code <c>InputRejected</c> when too large.</exception>
        public void ValidateBytes(long byteCount)
        {
            if (byteCount > MaxBytes)
                throw new OcrException($"Payload size {byteCount} exceeds MaxBytes {MaxBytes}.", "InputRejected");
        }

        /// <summary>
        /// Validates decoded image dimensions.
        /// </summary>
        /// <exception cref="OcrException">Thrown with code <c>InputRejected</c> when the pixel budget is exceeded.</exception>
        public void ValidatePixels(int width, int height)
        {
            long pixels = (long)width * height;
            if (pixels > MaxPixels)
                throw new OcrException($"Image pixels {pixels} exceed MaxPixels {MaxPixels}.", "InputRejected");
        }
    }
}
