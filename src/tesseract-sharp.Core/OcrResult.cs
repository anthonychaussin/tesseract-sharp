namespace tesseract_sharp.Core
{
    /// <summary>
    /// OCR recognition result.
    /// </summary>
    public sealed class OcrResult
    {
        /// <summary>
        /// Recognized text.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Mean confidence score (0-100) when available.
        /// </summary>
        public float? Confidence { get; init; }

        /// <summary>
        /// Per-word details when requested via <see cref="OcrOptions.IncludeWords"/>
        /// or <see cref="OcrOptions.EstimateFontAttributes"/>.
        /// </summary>
        public IReadOnlyList<OcrWord>? Words { get; init; }

        /// <summary>
        /// hOCR markup when requested via <see cref="OcrOptions.IncludeHocr"/>.
        /// </summary>
        public string? Hocr { get; init; }
    }
}
