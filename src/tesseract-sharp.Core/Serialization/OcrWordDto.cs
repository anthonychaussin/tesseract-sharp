namespace tesseract_sharp.Core
{
    /// <summary>
    /// Word DTO for schema v1.
    /// </summary>
    public sealed class OcrWordDto
    {
        /// <summary>Word text.</summary>
        public string Text { get; init; } = string.Empty;

        /// <summary>Word confidence.</summary>
        public float Confidence { get; init; }

        /// <summary>Left bound.</summary>
        public int Left { get; init; }

        /// <summary>Top bound.</summary>
        public int Top { get; init; }

        /// <summary>Right bound.</summary>
        public int Right { get; init; }

        /// <summary>Bottom bound.</summary>
        public int Bottom { get; init; }

        /// <summary>Maps a runtime word.</summary>
        public static OcrWordDto FromWord(OcrWord word) => new()
        {
            Text = word.Text,
            Confidence = word.Confidence,
            Left = word.Left,
            Top = word.Top,
            Right = word.Right,
            Bottom = word.Bottom
        };
    }
}
