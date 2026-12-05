using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrTextCorrectorTests
    {
        [Fact]
        public void CorrectIbanToken_FixesCommonConfusions()
        {
            string corrected = OcrTextCorrector.CorrectIbanToken("FR14 2OO4 lOlO");
            Assert.StartsWith("FR14", corrected);
            Assert.DoesNotContain('O', corrected[4..]);
        }

        [Fact]
        public void Correct_CollapsesExtraWhitespace()
        {
            string corrected = OcrTextCorrector.Correct("Hello    world");
            Assert.Equal("Hello world", corrected);
        }
    }
}
