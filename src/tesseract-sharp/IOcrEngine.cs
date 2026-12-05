namespace tesseract_sharp
{
    /// <summary>
    /// OCR engine instance that processes images.
    /// </summary>
    /// <remarks>
    /// A single <see cref="IOcrEngine"/> instance is not thread-safe.
    /// Create one engine per worker when processing in parallel.
    /// </remarks>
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

        /// <summary>
        /// Reads text from an image file asynchronously.
        /// </summary>
        /// <remarks>Tesseract recognition remains synchronous; work is offloaded via <see cref="Task.Run(System.Action)"/>.</remarks>
        Task<OcrResult> ReadAsync(string imagePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads text from an image stream asynchronously.
        /// </summary>
        Task<OcrResult> ReadAsync(Stream imageStream, CancellationToken cancellationToken = default);

        /// <summary>
        /// Reconstructs a table heuristically from word bounding boxes.
        /// </summary>
        OcrTable ReadTable(string imagePath);

        /// <summary>
        /// Reconstructs a table heuristically from word bounding boxes.
        /// </summary>
        OcrTable ReadTable(Stream imageStream);
    }
}
