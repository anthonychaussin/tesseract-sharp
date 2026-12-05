using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrJsonTests
    {
        [Fact]
        public void Serialize_RoundTripsSchemaVersion()
        {
            var result = new OcrResult
            {
                Text = "hello",
                Confidence = 90f,
                IsReliable = true,
                Words =
                [
                    new OcrWord { Text = "hello", Confidence = 91f, Left = 1, Top = 2, Right = 10, Bottom = 20 }
                ]
            };

            string json = OcrJson.Serialize(result);
            Assert.Contains("\"schemaVersion\":1", json, StringComparison.Ordinal);
            Assert.Contains("hello", json, StringComparison.Ordinal);

            OcrResultDto dto = OcrJson.Deserialize(json);
            Assert.Equal(1, dto.SchemaVersion);
            Assert.Equal("hello", dto.Text);
            Assert.NotNull(dto.Words);
            Assert.Single(dto.Words!);
        }
    }
}
