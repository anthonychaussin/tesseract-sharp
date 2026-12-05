namespace tesseract_sharp.Core
{
    /// <summary>
    /// Result of one item in a batch OCR run.
    /// </summary>
    public sealed class OcrBatchItem
    {
        /// <summary>
        /// Input image path.
        /// </summary>
        public required string Path { get; init; }

        /// <summary>
        /// OCR result when recognition succeeded.
        /// </summary>
        public OcrResult? Result { get; init; }

        /// <summary>
        /// Exception when recognition failed for this path.
        /// </summary>
        public Exception? Exception { get; init; }
    }
}
