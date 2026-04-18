using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrOptionsTests
    {
        [Fact]
        public void Defaults_AreExpected()
        {
            var options = new OcrOptions();

            Assert.Equal("eng", options.Language);
            Assert.Null(options.TessdataPath);
            Assert.Equal(PageSegMode.Auto, options.PageSegMode);
            Assert.Equal(EngineMode.Default, options.EngineMode);
            Assert.False(options.AllowDownload);
        }

        [Fact]
        public void EngineMode_IsConfigurable()
        {
            var options = new OcrOptions
            {
                EngineMode = EngineMode.LstmOnly
            };

            Assert.Equal(EngineMode.LstmOnly, options.EngineMode);
        }
    }
}
