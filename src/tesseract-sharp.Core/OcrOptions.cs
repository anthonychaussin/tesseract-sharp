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
        /// Collect per-line layout in <see cref="OcrResult.Lines"/>.
        /// </summary>
        public bool IncludeLines { get; init; }

        /// <summary>
        /// Collect per-paragraph layout in <see cref="OcrResult.Paragraphs"/>.
        /// </summary>
        public bool IncludeParagraphs { get; init; }

        /// <summary>
        /// Collect per-block layout in <see cref="OcrResult.Blocks"/>.
        /// </summary>
        public bool IncludeBlocks { get; init; }

        /// <summary>
        /// Also return hOCR markup in <see cref="OcrResult.Hocr"/>.
        /// Useful with <see cref="EstimateFontAttributes"/> for rich output.
        /// </summary>
        public bool IncludeHocr { get; init; }

        /// <summary>
        /// Also return ALTO XML in <see cref="OcrResult.Alto"/>.
        /// </summary>
        public bool IncludeAlto { get; init; }

        /// <summary>
        /// Also return PAGE XML in <see cref="OcrResult.PageXml"/>.
        /// </summary>
        public bool IncludePageXml { get; init; }

        /// <summary>
        /// Optional region of interest applied after loading the image.
        /// </summary>
        public OcrRect? Region { get; init; }

        /// <summary>
        /// Extra Tesseract variables applied after engine init
        /// (e.g. <c>tessedit_char_whitelist</c>).
        /// </summary>
        public IReadOnlyDictionary<string, string>? Variables { get; init; }

        /// <summary>
        /// Returns a shallow copy with selected properties overridden.
        /// </summary>
        public OcrOptions With(
            bool? includeWords = null,
            bool? includeLines = null,
            bool? includeParagraphs = null,
            bool? includeBlocks = null,
            bool? includeHocr = null,
            bool? includeAlto = null,
            bool? includePageXml = null,
            OcrRect? region = null,
            bool clearRegion = false)
        {
            return new OcrOptions
            {
                Language = Language,
                TessdataPath = TessdataPath,
                PageSegMode = PageSegMode,
                EngineMode = EngineMode,
                AllowDownload = AllowDownload,
                AutoColumns = AutoColumns,
                EstimateFontAttributes = EstimateFontAttributes,
                IncludeWords = includeWords ?? IncludeWords,
                IncludeLines = includeLines ?? IncludeLines,
                IncludeParagraphs = includeParagraphs ?? IncludeParagraphs,
                IncludeBlocks = includeBlocks ?? IncludeBlocks,
                IncludeHocr = includeHocr ?? IncludeHocr,
                IncludeAlto = includeAlto ?? IncludeAlto,
                IncludePageXml = includePageXml ?? IncludePageXml,
                Region = clearRegion ? null : (region ?? Region),
                Variables = Variables
            };
        }
    }
}
