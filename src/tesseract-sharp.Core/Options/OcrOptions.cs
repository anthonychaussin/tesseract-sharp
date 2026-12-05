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
        public string Language { get; set; } = "eng";

        /// <summary>
        /// Optional tessdata directory. If null, a per-user cache is used
        /// (<see cref="TessdataKind"/> selects the download repository).
        /// </summary>
        public string? TessdataPath { get; set; }

        /// <summary>
        /// Which tessdata repository to download from when models are missing.
        /// Default is <see cref="TessdataKind.Fast"/> for throughput; set
        /// <see cref="TessdataKind.Best"/> when accuracy matters more.
        /// </summary>
        public TessdataKind TessdataKind { get; set; } = TessdataKind.Fast;

        /// <summary>
        /// Page segmentation mode.
        /// </summary>
        public PageSegMode PageSegMode { get; set; } = PageSegMode.Auto;

        /// <summary>
        /// Engine mode selection.
        /// </summary>
        public EngineMode EngineMode { get; set; } = EngineMode.Default;

        /// <summary>
        /// Allow downloading missing tessdata files from the official repository.
        /// </summary>
        public bool AllowDownload { get; set; } = true;

        /// <summary>
        /// Recognize multi-column pages (e.g. newspapers) column by column.
        /// Maps to Tesseract <c>textord_auto_columns</c> (5.5.5+).
        /// </summary>
        public bool AutoColumns { get; set; }

        /// <summary>
        /// Estimate bold / italic / underline for LSTM words and populate
        /// <see cref="OcrResult.Words"/>. Maps to <c>lstm_font_attributes</c> (5.5.5+).
        /// </summary>
        public bool EstimateFontAttributes { get; set; }

        /// <summary>
        /// Collect per-word text, confidence and bounding boxes in
        /// <see cref="OcrResult.Words"/>. Implied when
        /// <see cref="EstimateFontAttributes"/> is enabled.
        /// Off by default — enable only when you need boxes/layout.
        /// </summary>
        public bool IncludeWords { get; set; }

        /// <summary>
        /// Collect per-line layout in <see cref="OcrResult.Lines"/>.
        /// </summary>
        public bool IncludeLines { get; set; }

        /// <summary>
        /// Collect per-paragraph layout in <see cref="OcrResult.Paragraphs"/>.
        /// </summary>
        public bool IncludeParagraphs { get; set; }

        /// <summary>
        /// Collect per-block layout in <see cref="OcrResult.Blocks"/>.
        /// </summary>
        public bool IncludeBlocks { get; set; }

        /// <summary>
        /// Also return hOCR markup in <see cref="OcrResult.Hocr"/>.
        /// Useful with <see cref="EstimateFontAttributes"/> for rich output.
        /// </summary>
        public bool IncludeHocr { get; set; }

        /// <summary>
        /// Also return ALTO XML in <see cref="OcrResult.Alto"/>.
        /// </summary>
        public bool IncludeAlto { get; set; }

        /// <summary>
        /// Also return PAGE XML in <see cref="OcrResult.PageXml"/>.
        /// </summary>
        public bool IncludePageXml { get; set; }

        /// <summary>
        /// Also return TSV text in <see cref="OcrResult.Tsv"/>.
        /// </summary>
        public bool IncludeTsv { get; set; }

        /// <summary>
        /// Also return BOX text in <see cref="OcrResult.BoxText"/>.
        /// </summary>
        public bool IncludeBoxText { get; set; }

        /// <summary>
        /// Also return LSTM BOX text in <see cref="OcrResult.LstmBoxText"/>.
        /// </summary>
        public bool IncludeLstmBoxText { get; set; }

        /// <summary>
        /// Optional region of interest applied after loading the image.
        /// </summary>
        public OcrRect? Region { get; set; }

        /// <summary>
        /// Extra Tesseract variables applied after engine init
        /// (e.g. <c>tessedit_char_whitelist</c>).
        /// </summary>
        public IReadOnlyDictionary<string, string>? Variables { get; set; }

        /// <summary>
        /// Leptonica preprocessing before recognition.
        /// Defaults to <see cref="OcrPreprocessOptions.Auto"/> (adaptive deskew + binarize).
        /// Set to <see langword="null"/> (or <c>With(clearPreprocess: true)</c>) to disable.
        /// </summary>
        public OcrPreprocessOptions? Preprocess { get; set; } = OcrPreprocessOptions.Auto;

        /// <summary>
        /// Minimum per-word confidence (0-100). Words below this are listed in
        /// <see cref="OcrResult.LowConfidenceWords"/>.
        /// </summary>
        public float? MinWordConfidence { get; set; }

        /// <summary>
        /// Minimum mean page confidence (0-100). Below this, <see cref="OcrResult.IsReliable"/> is false.
        /// </summary>
        public float? MinMeanConfidence { get; set; }

        /// <summary>
        /// When true, words under <see cref="MinWordConfidence"/> are dropped from reconstructed text.
        /// </summary>
        public bool DropLowConfidenceWords { get; set; }

        /// <summary>
        /// Apply <see cref="OcrTextCorrector"/> after recognition.
        /// </summary>
        public bool ApplyTextCorrection { get; set; }

        /// <summary>
        /// Detect script/language via OSD and re-run recognition with the detected language when possible.
        /// </summary>
        public bool AutoLanguage { get; set; }

        /// <summary>
        /// Dual-pass consensus mode.
        /// </summary>
        public OcrConsensusMode ConsensusMode { get; set; } = OcrConsensusMode.Single;

        /// <summary>
        /// Optional input validation policy applied before decoding images.
        /// </summary>
        public OcrInputPolicy? InputPolicy { get; set; }

        /// <summary>
        /// Optional post-processors applied after building the recognition result.
        /// </summary>
        public IList<IOcrPostProcessor>? PostProcessors { get; set; }

        /// <summary>
        /// Optional path to a user words dictionary file (one word per line).
        /// </summary>
        public string? UserWordsPath { get; set; }

        /// <summary>
        /// Optional path to a user patterns file.
        /// </summary>
        public string? UserPatternsPath { get; set; }

        /// <summary>
        /// Text-only defaults (no layout collections, no preprocess).
        /// </summary>
        public static OcrOptions TextOnly() => new();

        /// <summary>
        /// Enables word + line layout collection.
        /// </summary>
        public static OcrOptions WithLayout() => new()
        {
            IncludeWords = true,
            IncludeLines = true
        };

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
            bool? includeTsv = null,
            bool? includeBoxText = null,
            OcrRect? region = null,
            bool clearRegion = false,
            string? language = null,
            OcrPreprocessOptions? preprocess = null,
            bool clearPreprocess = false,
            bool? applyTextCorrection = null,
            TessdataKind? tessdataKind = null)
        {
            return new OcrOptions
            {
                Language = language ?? Language,
                TessdataPath = TessdataPath,
                TessdataKind = tessdataKind ?? TessdataKind,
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
                IncludeTsv = includeTsv ?? IncludeTsv,
                IncludeBoxText = includeBoxText ?? IncludeBoxText,
                IncludeLstmBoxText = IncludeLstmBoxText,
                Region = clearRegion ? null : (region ?? Region),
                Variables = Variables,
                Preprocess = clearPreprocess ? null : (preprocess ?? Preprocess),
                MinWordConfidence = MinWordConfidence,
                MinMeanConfidence = MinMeanConfidence,
                DropLowConfidenceWords = DropLowConfidenceWords,
                ApplyTextCorrection = applyTextCorrection ?? ApplyTextCorrection,
                AutoLanguage = AutoLanguage,
                ConsensusMode = ConsensusMode,
                InputPolicy = InputPolicy,
                PostProcessors = PostProcessors,
                UserWordsPath = UserWordsPath,
                UserPatternsPath = UserPatternsPath
            };
        }
    }
}
