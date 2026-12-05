using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrPresetsTests
    {
        [Fact]
        public void Invoice_HasFrenchLanguageAndPreprocess()
        {
            Assert.Contains("fra", OcrPresets.Invoice.Language, StringComparison.OrdinalIgnoreCase);
            Assert.True(OcrPresets.Invoice.IncludeWords);
            Assert.NotNull(OcrPresets.Invoice.Preprocess);
            Assert.True(OcrPresets.Invoice.ApplyTextCorrection);
        }

        [Fact]
        public void DigitsOnly_HasWhitelist()
        {
            Assert.NotNull(OcrPresets.DigitsOnly.Variables);
            Assert.True(OcrPresets.DigitsOnly.Variables!.ContainsKey("tessedit_char_whitelist"));
        }

        [Fact]
        public void LicensePlate_ScalesAndBinarizes()
        {
            Assert.NotNull(OcrPresets.LicensePlate.Preprocess);
            Assert.True(OcrPresets.LicensePlate.Preprocess!.Binarize);
            Assert.Equal(2f, OcrPresets.LicensePlate.Preprocess.Scale);
        }
    }
}
