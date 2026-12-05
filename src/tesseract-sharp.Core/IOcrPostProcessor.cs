namespace tesseract_sharp.Core
{
    /// <summary>
    /// Post-processes an <see cref="OcrResult"/> after recognition.
    /// </summary>
    public interface IOcrPostProcessor
    {
        /// <summary>
        /// Transforms a recognition result.
        /// </summary>
        OcrResult Process(OcrResult result);
    }
}