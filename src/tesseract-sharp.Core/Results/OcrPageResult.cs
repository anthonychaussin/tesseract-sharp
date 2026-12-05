namespace tesseract_sharp.Core
{
    /// <summary>
    /// OCR result for a single page of a multi-page document.
    /// </summary>
    public sealed class OcrPageResult
    {
        /// <summary>
        /// Zero-based page index.
        /// </summary>
        public int PageIndex { get; init; }

        /// <summary>
        /// Recognition result for the page.
        /// </summary>
        public required OcrResult Result { get; init; }
    }
}
