using System.Text.RegularExpressions;
using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrTextSearchTests
    {
        [Fact]
        public void Contains_IsCaseInsensitiveByDefault()
        {
            Assert.True(OcrTextSearch.Contains("Hello Oliver Twist", "oliver"));
            Assert.False(OcrTextSearch.Contains("Hello", "Oliver"));
        }

        [Fact]
        public void FindText_ReturnsIndexes()
        {
            IReadOnlyList<OcrMatch> matches = OcrTextSearch.FindText("aaa bbb aaa", "aaa");
            Assert.Equal(2, matches.Count);
            Assert.Equal(0, matches[0].Index);
            Assert.Equal(8, matches[1].Index);
        }

        [Fact]
        public void FindMatches_SupportsRegex()
        {
            IReadOnlyList<OcrMatch> matches = OcrTextSearch.FindMatches(
                "Order A12 and B34",
                new Regex(@"[A-Z]\d{2}"));

            Assert.Equal(2, matches.Count);
            Assert.Equal("A12", matches[0].Value);
            Assert.Equal("B34", matches[1].Value);
        }
    }
}
