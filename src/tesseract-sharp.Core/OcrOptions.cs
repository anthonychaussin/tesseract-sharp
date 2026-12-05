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
        public bool AllowDownload { get; init; } = true;

        /// <summary>
        /// Recognize multi-column pages (e.g. newspapers) column by column.
        /// Maps to Tesseract <c>textord_auto_columns</c> (5.5.5+).
        /// </summary>
        public bool AutoColumns { get; init; }

        /// <summary>
        /// Estimate bold / italic / underline for LSTM words and populate
        /// <see cref="OcrResult.Words"/>. Maps to <c>lstm_font_attributes</c> (5.5.5+).
        /// </summary>
        public bool EstimateFontAttributes { get; init; }

        /// <summary>
        /// Collect per-word text, confidence and bounding boxes in
        /// <see cref="OcrResult.Words"/>. Implied when
        /// <see cref="EstimateFontAttributes"/> is enabled.
        /// </summary>
        public bool IncludeWords { get; init; }

        /// <summary>
        /// Also return hOCR markup in <see cref="OcrResult.Hocr"/>.
        /// Useful with <see cref="EstimateFontAttributes"/> for rich output.
        /// </summary>
        public bool IncludeHocr { get; init; }

        /// <summary>
        /// Extra Tesseract variables applied after engine init
        /// (e.g. <c>tessedit_char_whitelist</c>).
        /// </summary>
        public IReadOnlyDictionary<string, string>? Variables { get; init; }
    }
}
