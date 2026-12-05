namespace tesseract_sharp.Core
{
    /// <summary>
    /// Limits accepted OCR inputs before decoding.
    /// </summary>
    public sealed class OcrInputPolicy
    {
        public static OcrInputPolicy Default { get; } = new();

        public long MaxBytes { get; init; } = 50L * 1024 * 1024;
        public long MaxPixels { get; init; } = 40_000_000;
        public TimeSpan? Timeout { get; init; }
        public IReadOnlySet<string> AllowedExtensions { get; init; } =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp", ".webp", ".gif"
            };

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

        public void ValidateBytes(long byteCount)
        {
            if (byteCount > MaxBytes)
                throw new OcrException($"Payload size {byteCount} exceeds MaxBytes {MaxBytes}.", "InputRejected");
        }

        public void ValidatePixels(int width, int height)
        {
            long pixels = (long)width * height;
            if (pixels > MaxPixels)
                throw new OcrException($"Image pixels {pixels} exceed MaxPixels {MaxPixels}.", "InputRejected");
        }
    }
}