using System.Text.Json.Serialization;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Source-generated JSON serializer context for OCR schema v1 DTOs.
    /// </summary>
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
