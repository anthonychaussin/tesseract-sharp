using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrTableBuilderTests
    {
        [Fact]
        public void Build_ClustersSyntheticGrid()
        {
            var words = new List<OcrWord>
            {
                Word("Name", 10, 10, 60, 30),
                Word("Qty", 100, 10, 140, 30),
                Word("Price", 200, 10, 260, 30),
                Word("Apple", 10, 50, 70, 70),
                Word("2", 110, 50, 130, 70),
                Word("1.50", 210, 50, 260, 70),
                Word("Pear", 12, 90, 60, 110),
                Word("1", 112, 90, 128, 110),
                Word("2.00", 208, 90, 258, 110),
            };

            OcrTable table = OcrTableBuilder.Build(words);

            Assert.Equal(3, table.RowCount);
            Assert.Equal(3, table.ColumnCount);
            Assert.Equal("Name", table.GetText(0, 0));
            Assert.Equal("Qty", table.GetText(0, 1));
            Assert.Equal("Price", table.GetText(0, 2));
            Assert.Equal("Apple", table.GetText(1, 0));
            Assert.Equal("2", table.GetText(1, 1));
            Assert.Equal("1.50", table.GetText(1, 2));
            Assert.Equal("Pear", table.GetText(2, 0));
        }

        [Fact]
        public void Build_EmptyWords_ReturnsEmptyTable()
        {
            OcrTable table = OcrTableBuilder.Build(Array.Empty<OcrWord>());
            Assert.Equal(0, table.RowCount);
            Assert.Equal(0, table.ColumnCount);
            Assert.Empty(table.Cells);
        }

        private static OcrWord Word(string text, int left, int top, int right, int bottom)
            => new()
            {
                Text = text,
                Confidence = 90,
                Left = left,
                Top = top,
                Right = right,
                Bottom = bottom
            };
    }
}
