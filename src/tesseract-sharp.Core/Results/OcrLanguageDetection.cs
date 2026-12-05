namespace tesseract_sharp.Core
{
    /// <summary>
    /// Result of OSD-based language / script detection.
    /// </summary>
    public sealed class OcrLanguageDetection
    {
        /// <summary>
        /// Best-effort ISO-ish language code (e.g. eng, fra) when parsed from OSD.
        /// </summary>
        public string? Language { get; init; }

        /// <summary>
        /// Detected script name when available.
        /// </summary>
        public string? Script { get; init; }

        /// <summary>
        /// Orientation in degrees clockwise (0, 90, 180, 270) when available.
        /// </summary>
        public int? OrientationDegrees { get; init; }

        /// <summary>
        /// Raw OSD text returned by Tesseract.
        /// </summary>
        public string RawOsd { get; init; } = string.Empty;
    }
}
