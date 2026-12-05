namespace tesseract_sharp.Core
{
    /// <summary>
    /// Leptonica-backed image preprocessing applied before recognition.
    /// </summary>
    public sealed class OcrPreprocessOptions
    {
        /// <summary>
        /// Detect and correct page skew.
        /// </summary>
        public bool Deskew { get; set; }

        /// <summary>
        /// Apply adaptive Otsu binarization.
        /// </summary>
        public bool Binarize { get; set; }

        /// <summary>
        /// Uniform scale factor (1.0 = no scaling). Values &lt;= 0 are ignored.
        /// </summary>
        public float Scale { get; set; } = 1f;
    }
}
