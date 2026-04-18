namespace tesseract_sharp.Core
{
    /// <summary>
    /// Options that control OCR execution.
    /// </summary>
    public sealed class OcrOptions
    {
        /// <summary>
        /// Tesseract language code (default: eng).
        /// </summary>
        public string Language { get; init; } = "eng";

        /// <summary>
        /// Optional tessdata directory. If null, packaged data is used.
        /// </summary>
        public string? TessdataPath { get; init; }

        /// <summary>
        /// Page segmentation mode.
        /// </summary>
        public PageSegMode PageSegMode { get; init; } = PageSegMode.Auto;

        /// <summary>
        /// Engine mode selection.
        /// </summary>
        public EngineMode EngineMode { get; init; } = EngineMode.Default;

        /// <summary>
        /// Allow downloading missing tessdata files from the official repository.
        /// </summary>
        public bool AllowDownload { get; init; }
    }
}
