using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrDiffTests
    {
        [Fact]
        public void Compare_IdenticalTexts_AreSimilar()
        {
            OcrDiffResult diff = OcrDiff.Compare("hello world", "hello world");
            Assert.Equal(1f, diff.Similarity);
            Assert.Empty(diff.Added);
            Assert.Empty(diff.Removed);
        }

        [Fact]
        public void Compare_DetectsAddedAndRemovedTokens()
        {
            OcrDiffResult diff = OcrDiff.Compare("alpha beta", "alpha gamma");
            Assert.Contains("gamma", diff.Added);
            Assert.Contains("beta", diff.Removed);
            Assert.Contains("alpha", diff.Shared);
            Assert.InRange(diff.Similarity, 0.3f, 0.9f);
        }

        [Fact]
        public void Compare_AlignByLines()
        {
            OcrDiffResult diff = OcrDiff.Compare("line1\nline2", "line1\nline3", alignByLines: true);
            Assert.Contains("line2", diff.Removed);
            Assert.Contains("line3", diff.Added);
        }
    }
}
