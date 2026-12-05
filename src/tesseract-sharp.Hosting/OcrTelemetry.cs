using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace tesseract_sharp.Hosting
{
    /// <summary>
    /// OpenTelemetry-friendly ActivitySource / Meter for OCR operations.
    /// </summary>
    public static class OcrTelemetry
    {
        public const string ActivitySourceName = "TesseractOcrNet";
        public const string MeterName = "TesseractOcrNet";

        public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);
        public static Meter Meter { get; } = new(MeterName);

        private static readonly Counter<long> ReadCounter = Meter.CreateCounter<long>("ocr.reads");
        private static readonly Histogram<double> ReadDurationMs = Meter.CreateHistogram<double>("ocr.read.duration_ms");

        public static Activity? StartRead(string operation, string? language = null)
        {
            Activity? activity = ActivitySource.StartActivity($"ocr.{operation}", ActivityKind.Internal);
            if (activity is not null && !string.IsNullOrWhiteSpace(language))
                activity.SetTag("ocr.language", language);
            return activity;
        }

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