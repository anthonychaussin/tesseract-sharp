using tesseract_sharp;
using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrEnginePoolTests
    {
        [Fact]
        public void Constructor_RejectsInvalidSize()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new OcrEnginePool(new OcrOptions(), maxSize: 0));
        }
    }
}
