using System.Text.Json;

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
}
