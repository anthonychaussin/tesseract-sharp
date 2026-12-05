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
            Assert.True(options.AllowDownload);
            Assert.Equal(TessdataKind.Fast, options.TessdataKind);
            Assert.False(options.AutoColumns);
            Assert.False(options.EstimateFontAttributes);
            Assert.False(options.IncludeWords);
            Assert.False(options.IncludeLines);
            Assert.False(options.IncludeParagraphs);
            Assert.False(options.IncludeBlocks);
            Assert.False(options.IncludeHocr);
            Assert.False(options.IncludeAlto);
            Assert.False(options.IncludePageXml);
            Assert.Null(options.Region);
            Assert.Null(options.Variables);
            Assert.NotNull(options.Preprocess);
            Assert.True(options.Preprocess!.Deskew);
            Assert.True(options.Preprocess.Binarize);
            Assert.True(options.Preprocess.Adaptive);
        }

        [Fact]
        public void Preprocess_DefaultIsAdaptive_AndCanBeDisabled()
        {
            Assert.True(OcrPreprocessOptions.Auto.Adaptive);
            Assert.False(OcrPreprocessOptions.Aggressive.Adaptive);
            Assert.True(OcrPreprocessOptions.Auto.HasWork);

            OcrOptions disabled = new OcrOptions().With(clearPreprocess: true);
            Assert.Null(disabled.Preprocess);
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

        [Fact]
        public void NewFeatures_AreConfigurable()
        {
            var options = new OcrOptions
            {
                AutoColumns = true,
                EstimateFontAttributes = true,
                IncludeWords = true,
                IncludeHocr = true,
                Variables = new Dictionary<string, string>
                {
                    ["tessedit_char_whitelist"] = "0123456789"
                }
            };

            Assert.True(options.AutoColumns);
            Assert.True(options.EstimateFontAttributes);
            Assert.True(options.IncludeWords);
            Assert.True(options.IncludeHocr);
            Assert.Equal("0123456789", options.Variables["tessedit_char_whitelist"]);
        }
    }
}
