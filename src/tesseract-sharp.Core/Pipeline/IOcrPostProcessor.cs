namespace tesseract_sharp.Core
{
    /// <summary>
    /// Post-processes an <see cref="OcrResult"/> after recognition (correction, normalization, enrichment).
    /// </summary>
    public interface IOcrPostProcessor
    {
        /// <summary>
        /// Transforms a recognition result.
        /// </summary>
        /// <param name="result">Incoming OCR result.</param>
        /// <returns>Possibly modified result. Implementations should treat inputs as immutable.</returns>
        OcrResult Process(OcrResult result);
    }
}
