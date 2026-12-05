namespace tesseract_sharp.Core
{
    /// <summary>
    /// Versioned OCR result DTO (schema version 1).
    /// </summary>
    public sealed class OcrResultDto
    {
        /// <summary>
        /// Schema version. Always 1 for this contract.
        /// </summary>
        public int SchemaVersion { get; init; } = 1;

        /// <summary>
        /// Recognized text.
        /// </summary>
        public string Text { get; init; } = string.Empty;

        /// <summary>
        /// Mean confidence when available.
        /// </summary>
        public float? Confidence { get; init; }

        /// <summary>
        /// Whether the result passed confidence gates.
        /// </summary>
        public bool? IsReliable { get; init; }

        /// <summary>
        /// Words when present.
        /// </summary>
        public IReadOnlyList<OcrWordDto>? Words { get; init; }

        /// <summary>
        /// Lines when present.
        /// </summary>
        public IReadOnlyList<OcrSpanDto>? Lines { get; init; }

        /// <summary>
        /// Paragraphs when present.
        /// </summary>
        public IReadOnlyList<OcrSpanDto>? Paragraphs { get; init; }

        /// <summary>
        /// Blocks when present.
        /// </summary>
        public IReadOnlyList<OcrSpanDto>? Blocks { get; init; }

        /// <summary>
        /// Creates a DTO from a runtime result.
        /// </summary>
        public static OcrResultDto FromResult(OcrResult result)
        {
            return new OcrResultDto
            {
                SchemaVersion = 1,
                Text = result.Text,
                Confidence = result.Confidence,
                IsReliable = result.IsReliable,
                Words = MapWords(result.Words),
                Lines = MapLines(result.Lines),
                Paragraphs = MapParagraphs(result.Paragraphs),
                Blocks = MapBlocks(result.Blocks)
            };
        }

        private static List<OcrWordDto>? MapWords(IReadOnlyList<OcrWord>? words)
        {
            if (words is null)
                return null;

            var list = new List<OcrWordDto>(words.Count);
            for (int i = 0; i < words.Count; i++)
                list.Add(OcrWordDto.FromWord(words[i]));
            return list;
        }

        private static List<OcrSpanDto>? MapLines(IReadOnlyList<OcrLine>? lines)
        {
            if (lines is null)
                return null;

            var list = new List<OcrSpanDto>(lines.Count);
            for (int i = 0; i < lines.Count; i++)
                list.Add(OcrSpanDto.FromLine(lines[i]));
            return list;
        }

        private static List<OcrSpanDto>? MapParagraphs(IReadOnlyList<OcrParagraph>? paragraphs)
        {
            if (paragraphs is null)
                return null;

            var list = new List<OcrSpanDto>(paragraphs.Count);
            for (int i = 0; i < paragraphs.Count; i++)
                list.Add(OcrSpanDto.FromParagraph(paragraphs[i]));
            return list;
        }

        private static List<OcrSpanDto>? MapBlocks(IReadOnlyList<OcrBlock>? blocks)
        {
            if (blocks is null)
                return null;

            var list = new List<OcrSpanDto>(blocks.Count);
            for (int i = 0; i < blocks.Count; i++)
                list.Add(OcrSpanDto.FromBlock(blocks[i]));
            return list;
        }
    }
}
