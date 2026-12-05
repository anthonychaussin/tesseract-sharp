namespace tesseract_sharp.Core
{
    /// <summary>
    /// A rectangular region of interest in image pixel coordinates.
    /// </summary>
    public readonly struct OcrRect : IEquatable<OcrRect>
    {
        /// <summary>
        /// Creates a new rectangle.
        /// </summary>
        public OcrRect(int left, int top, int width, int height)
        {
            if (width < 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            Left = left;
            Top = top;
            Width = width;
            Height = height;
        }

        /// <summary>
        /// Left edge in image pixels.
        /// </summary>
        public int Left { get; }

        /// <summary>
        /// Top edge in image pixels.
        /// </summary>
        public int Top { get; }

        /// <summary>
        /// Width in pixels.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Height in pixels.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Right edge (exclusive of width semantics used by Tesseract: left + width).
        /// </summary>
        public int Right => Left + Width;

        /// <summary>
        /// Bottom edge (top + height).
        /// </summary>
        public int Bottom => Top + Height;

        /// <inheritdoc />
        public bool Equals(OcrRect other)
            => Left == other.Left && Top == other.Top && Width == other.Width && Height == other.Height;

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is OcrRect other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Left, Top, Width, Height);

        /// <inheritdoc />
        public override string ToString() => $"[{Left},{Top} {Width}x{Height}]";

        /// <summary>
        /// Equality operator.
        /// </summary>
        public static bool operator ==(OcrRect left, OcrRect right) => left.Equals(right);

        /// <summary>
        /// Inequality operator.
        /// </summary>
        public static bool operator !=(OcrRect left, OcrRect right) => !left.Equals(right);
    }
}
