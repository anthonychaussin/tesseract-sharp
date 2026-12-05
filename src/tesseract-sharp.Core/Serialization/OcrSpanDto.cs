namespace tesseract_sharp.Core
{
    /// <summary>
    /// Layout span DTO for schema v1 (lines, paragraphs, blocks).
    /// </summary>
    public sealed class OcrSpanDto
    {
        /// <summary>Span text.</summary>
        public string Text { get; init; } = string.Empty;

        /// <summary>Span confidence.</summary>
        public float Confidence { get; init; }

        /// <summary>Left bound.</summary>
        public int Left { get; init; }

        /// <summary>Top bound.</summary>
        public int Top { get; init; }

        /// <summary>Right bound.</summary>
        public int Right { get; init; }

        /// <summary>Bottom bound.</summary>
        public int Bottom { get; init; }

        /// <summary>Maps a line.</summary>
        public static OcrSpanDto FromLine(OcrLine line) => new()
        {
            Text = line.Text,
            Confidence = line.Confidence,
            Left = line.Left,
            Top = line.Top,
            Right = line.Right,
            Bottom = line.Bottom
        };

        /// <summary>Maps a paragraph.</summary>
        public static OcrSpanDto FromParagraph(OcrParagraph paragraph) => new()
        {
            Text = paragraph.Text,
            Confidence = paragraph.Confidence,
            Left = paragraph.Left,
            Top = paragraph.Top,
            Right = paragraph.Right,
            Bottom = paragraph.Bottom
        };

        /// <summary>Maps a block.</summary>
        public static OcrSpanDto FromBlock(OcrBlock block) => new()
        {
            Text = block.Text,
            Confidence = block.Confidence,
            Left = block.Left,
            Top = block.Top,
            Right = block.Right,
            Bottom = block.Bottom
        };
    }
}
