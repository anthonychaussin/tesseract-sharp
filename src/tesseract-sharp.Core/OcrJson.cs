using System.Text.Json;
using System.Text.Json.Serialization;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Stable JSON serialization helpers for OCR results (schema v1).
    /// </summary>
    public static class OcrJson
    {
        /// <summary>
        /// Serializes an <see cref="OcrResult"/> to schema v1 JSON.
        /// </summary>
        public static string Serialize(OcrResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            return JsonSerializer.Serialize(OcrResultDto.FromResult(result), OcrJsonSerializerContext.Default.OcrResultDto);
        }

        /// <summary>
        /// Deserializes schema v1 JSON into an <see cref="OcrResultDto"/>.
        /// </summary>
        public static OcrResultDto Deserialize(string json)
        {
            ArgumentNullException.ThrowIfNull(json);
            return JsonSerializer.Deserialize(json, OcrJsonSerializerContext.Default.OcrResultDto)
                   ?? throw new JsonException("Failed to deserialize OCR JSON.");
        }
    }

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
                Words = result.Words?.Select(OcrWordDto.FromWord).ToList(),
                Lines = result.Lines?.Select(OcrSpanDto.FromLine).ToList(),
                Paragraphs = result.Paragraphs?.Select(OcrSpanDto.FromParagraph).ToList(),
                Blocks = result.Blocks?.Select(OcrSpanDto.FromBlock).ToList()
            };
        }
    }

    /// <summary>
    /// Word DTO for schema v1.
    /// </summary>
    public sealed class OcrWordDto
    {
        /// <summary>Word text.</summary>
        public string Text { get; init; } = string.Empty;
        /// <summary>Word confidence.</summary>
        public float Confidence { get; init; }
        /// <summary>Left bound.</summary>
        public int Left { get; init; }
        /// <summary>Top bound.</summary>
        public int Top { get; init; }
        /// <summary>Right bound.</summary>
        public int Right { get; init; }
        /// <summary>Bottom bound.</summary>
        public int Bottom { get; init; }

        /// <summary>Maps a runtime word.</summary>
        public static OcrWordDto FromWord(OcrWord word) => new()
        {
            Text = word.Text,
            Confidence = word.Confidence,
            Left = word.Left,
            Top = word.Top,
            Right = word.Right,
            Bottom = word.Bottom
        };
    }

    /// <summary>
    /// Layout span DTO for schema v1.
    /// </summary>
    public sealed class OcrSpanDto
    {
        /// <summary>Span text.</summary>
        public string Text { get; init; } = string.Empty;
        /// <summary>Span confidence.</summary>
        public float Confidence { get; init; }
        /// <summary>Left bound.</summary>
        public int Left { get; init; }
        /// <summary>Top bound.</summary>
        public int Top { get; init; }
        /// <summary>Right bound.</summary>
        public int Right { get; init; }
        /// <summary>Bottom bound.</summary>
        public int Bottom { get; init; }

        /// <summary>Maps a line.</summary>
        public static OcrSpanDto FromLine(OcrLine line) => new()
        {
            Text = line.Text,
            Confidence = line.Confidence,
            Left = line.Left,
            Top = line.Top,
            Right = line.Right,
            Bottom = line.Bottom
        };

        /// <summary>Maps a paragraph.</summary>
        public static OcrSpanDto FromParagraph(OcrParagraph paragraph) => new()
        {
            Text = paragraph.Text,
            Confidence = paragraph.Confidence,
            Left = paragraph.Left,
            Top = paragraph.Top,
            Right = paragraph.Right,
            Bottom = paragraph.Bottom
        };

        /// <summary>Maps a block.</summary>
        public static OcrSpanDto FromBlock(OcrBlock block) => new()
        {
            Text = block.Text,
            Confidence = block.Confidence,
            Left = block.Left,
            Top = block.Top,
            Right = block.Right,
            Bottom = block.Bottom
        };
    }

    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false)]
    [JsonSerializable(typeof(OcrResultDto))]
    [JsonSerializable(typeof(OcrWordDto))]
    [JsonSerializable(typeof(OcrSpanDto))]
    [JsonSerializable(typeof(List<OcrWordDto>))]
    [JsonSerializable(typeof(List<OcrSpanDto>))]
    internal partial class OcrJsonSerializerContext : JsonSerializerContext
    {
    }
}
