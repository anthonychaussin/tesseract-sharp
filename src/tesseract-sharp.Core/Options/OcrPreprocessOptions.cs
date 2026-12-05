namespace tesseract_sharp.Core
{
    /// <summary>
    /// Leptonica-backed image preprocessing applied before recognition.
    /// </summary>
    /// <remarks>
    /// Enabled by default on <see cref="OcrOptions"/> via <see cref="Auto"/> (adaptive deskew + binarize).
    /// Set <see cref="OcrOptions.Preprocess"/> to <see langword="null"/> to disable entirely.
    /// </remarks>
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

        /// <summary>
        /// When true (default), skip steps that look unnecessary:
        /// deskew if skew confidence/angle is tiny; binarize if the PIX is already 1 bpp.
        /// Set to false to force every enabled step.
        /// </summary>
        public bool Adaptive { get; set; } = true;

        /// <summary>
        /// Returns whether any preprocessing step would change the image.
        /// </summary>
        public bool HasWork
            => Deskew
               || Binarize
               || (Scale > 0f && Math.Abs(Scale - 1f) > 0.001f);

        /// <summary>
        /// Deskew + binarize with adaptive guards (default optimization profile).
        /// </summary>
        public static OcrPreprocessOptions Auto => new()
        {
            Deskew = true,
            Binarize = true,
            Adaptive = true
        };

        /// <summary>
        /// Deskew + binarize always applied (can hurt clean digital PDFs).
        /// </summary>
        public static OcrPreprocessOptions Aggressive => new()
        {
            Deskew = true,
            Binarize = true,
            Adaptive = false
        };
    }
}
