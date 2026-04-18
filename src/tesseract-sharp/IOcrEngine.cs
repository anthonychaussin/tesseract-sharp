namespace tesseract_sharp
{
    /// <summary>
    /// OCR engine instance that processes images.
    /// </summary>
    public interface IOcrEngine : IDisposable
    {
        /// <summary>
        /// Reads text from the specified image file.
        /// </summary>
        /// <param name="imagePath">Path to the input image.</param>
        /// <returns>The OCR result.</returns>
        OcrResult Read(string imagePath);

        /// <summary>
        /// Reads text from an image stream.
        /// </summary>
        /// <param name="imageStream">Stream containing image data.</param>
        /// <returns>The OCR result.</returns>
        OcrResult Read(Stream imageStream);
    }
}
