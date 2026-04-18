using tesseract_sharp.Interop;
using tesseract_sharp.Loader;

namespace tesseract_sharp
{
    /// <summary>
    /// Convenience static OCR helpers.
    /// </summary>
    public static class Ocr
    {
        /// <summary>
        /// Reads text from the specified image and returns only the text.
        /// </summary>
        /// <param name="imagePath">Path to the input image.</param>
        /// <param name="options">Optional OCR configuration.</param>
        /// <returns>The recognized text.</returns>
        public static string ReadText(string imagePath, OcrOptions? options = null)
            => Read(imagePath, options).Text;

        /// <summary>
        /// Reads text from the specified image stream and returns only the text.
        /// </summary>
        /// <param name="imageStream">Stream containing image data.</param>
        /// <param name="options">Optional OCR configuration.</param>
        /// <returns>The recognized text.</returns>
        public static string ReadText(Stream imageStream, OcrOptions? options = null)
            => Read(imageStream, options).Text;

        /// <summary>
        /// Reads text from the specified image and returns a detailed result.
        /// </summary>
        /// <param name="imagePath">Path to the input image.</param>
        /// <param name="options">Optional OCR configuration.</param>
        /// <returns>The OCR result.</returns>
        public static OcrResult Read(string imagePath, OcrOptions? options = null)
        {
            using var engine = new OcrEngine(options ?? new OcrOptions());
            return engine.Read(imagePath);
        }

        /// <summary>
        /// Reads text from the specified image stream and returns a detailed result.
        /// </summary>
        /// <param name="imageStream">Stream containing image data.</param>
        /// <param name="options">Optional OCR configuration.</param>
        /// <returns>The OCR result.</returns>
        public static OcrResult Read(Stream imageStream, OcrOptions? options = null)
        {
            using var engine = new OcrEngine(options ?? new OcrOptions());
            return engine.Read(imageStream);
        }

        /// <summary>
        /// Returns the native Tesseract version string.
        /// </summary>
        /// <returns>The native library version.</returns>
        public static string GetNativeVersion()
        {
            TesseractNativeLoader.EnsureLoaded(typeof(NativeMethods).Assembly);
            var ptr = NativeMethods.TessVersion();
            return NativeMethods.PtrToUtf8String(ptr);
        }
    }
}
