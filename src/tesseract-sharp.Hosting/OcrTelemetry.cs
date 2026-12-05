using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace tesseract_sharp.Hosting
{
    /// <summary>
    /// OpenTelemetry-friendly <see cref="ActivitySource"/> / <see cref="Meter"/> for OCR operations.
    /// </summary>
    /// <remarks>
    /// Register the names with your exporter pipeline via <c>AddSource</c> / <c>AddMeter</c>,
    /// or call <see cref="OpenTelemetryServiceCollectionExtensions.AddOpenTelemetryOcr"/>.
    /// </remarks>
    public static class OcrTelemetry
    {
        /// <summary>
        /// Activity source name to pass to OpenTelemetry <c>AddSource</c>.
        /// </summary>
        public const string ActivitySourceName = "TesseractOcrNet";

        /// <summary>
        /// Meter name to pass to OpenTelemetry <c>AddMeter</c>.
        /// </summary>
        public const string MeterName = "TesseractOcrNet";

        /// <summary>
        /// Shared activity source for OCR spans (<c>ocr.read</c>, <c>ocr.batch</c>, …).
        /// </summary>
        public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);

        /// <summary>
        /// Shared meter exposing OCR counters and histograms.
        /// </summary>
        public static Meter Meter { get; } = new(MeterName);

        private static readonly Counter<long> ReadCounter = Meter.CreateCounter<long>("ocr.reads");
        private static readonly Histogram<double> ReadDurationMs = Meter.CreateHistogram<double>("ocr.read.duration_ms");

        /// <summary>
        /// Starts an OCR activity named <c>ocr.{operation}</c>.
        /// </summary>
        /// <param name="operation">Short operation label (for example <c>read</c>, <c>http</c>).</param>
        /// <param name="language">Optional tessdata language tag.</param>
        /// <returns>An activity when a listener is present; otherwise <see langword="null"/>.</returns>
        public static Activity? StartRead(string operation, string? language = null)
        {
            Activity? activity = ActivitySource.StartActivity($"ocr.{operation}", ActivityKind.Internal);
            if (activity is not null && !string.IsNullOrWhiteSpace(language))
                activity.SetTag("ocr.language", language);
            return activity;
        }

        /// <summary>
        /// Records a completed OCR operation on the shared meter.
        /// </summary>
        /// <param name="operation">Short operation label.</param>
        /// <param name="durationMs">Elapsed milliseconds.</param>
        /// <param name="success">Whether the operation succeeded.</param>
        /// <param name="language">Optional tessdata language tag.</param>
        public static void RecordRead(string operation, double durationMs, bool success, string? language = null)
        {
            TagList tags = new()
            {
                { "operation", operation },
                { "success", success }
            };
            if (!string.IsNullOrWhiteSpace(language))
                tags.Add("language", language!);

            ReadCounter.Add(1, tags);
            ReadDurationMs.Record(durationMs, tags);
        }
    }
}
