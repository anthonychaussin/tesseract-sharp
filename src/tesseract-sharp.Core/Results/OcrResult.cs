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
        /// Whether the result passed configured confidence gates.
        /// </summary>
        public bool IsReliable { get; init; } = true;

        /// <summary>
        /// Words under <see cref="OcrOptions.MinWordConfidence"/> when gating is enabled.
        /// </summary>
        public IReadOnlyList<OcrWord>? LowConfidenceWords { get; init; }

        /// <summary>
        /// Per-word details when requested via <see cref="OcrOptions.IncludeWords"/>
        /// or <see cref="OcrOptions.EstimateFontAttributes"/>.
        /// </summary>
        public IReadOnlyList<OcrWord>? Words { get; init; }

        /// <summary>
        /// Per-line details when requested via <see cref="OcrOptions.IncludeLines"/>.
        /// </summary>
        public IReadOnlyList<OcrLine>? Lines { get; init; }

        /// <summary>
        /// Per-paragraph details when requested via <see cref="OcrOptions.IncludeParagraphs"/>.
        /// </summary>
        public IReadOnlyList<OcrParagraph>? Paragraphs { get; init; }

        /// <summary>
        /// Per-block details when requested via <see cref="OcrOptions.IncludeBlocks"/>.
        /// </summary>
        public IReadOnlyList<OcrBlock>? Blocks { get; init; }

        /// <summary>
        /// hOCR markup when requested via <see cref="OcrOptions.IncludeHocr"/>.
        /// </summary>
        public string? Hocr { get; init; }

        /// <summary>
        /// ALTO XML when requested via <see cref="OcrOptions.IncludeAlto"/>.
        /// </summary>
        public string? Alto { get; init; }

        /// <summary>
        /// PAGE XML when requested via <see cref="OcrOptions.IncludePageXml"/>.
        /// </summary>
        public string? PageXml { get; init; }

        /// <summary>
        /// TSV text when requested via <see cref="OcrOptions.IncludeTsv"/>.
        /// </summary>
        public string? Tsv { get; init; }

        /// <summary>
        /// BOX text when requested via <see cref="OcrOptions.IncludeBoxText"/>.
        /// </summary>
        public string? BoxText { get; init; }

        /// <summary>
        /// LSTM BOX text when requested via <see cref="OcrOptions.IncludeLstmBoxText"/>.
        /// </summary>
        public string? LstmBoxText { get; init; }

        /// <summary>
        /// Serializes this result to schema v1 JSON.
        /// </summary>
        public string ToJson() => OcrJson.Serialize(this);
    }
}
