using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace tesseract_sharp.Hosting
{
    /// <summary>
    /// Registers OCR OpenTelemetry ActivitySource / Meter names for host exporters.
    /// </summary>
    public static class OpenTelemetryServiceCollectionExtensions
    {
        /// <summary>
        /// Marks OCR telemetry as available. Wire <see cref="OcrTelemetry.ActivitySourceName"/>
        /// and <see cref="OcrTelemetry.MeterName"/> into your OpenTelemetry pipeline
        /// (AddSource / AddMeter).
        /// </summary>
        public static IServiceCollection AddOpenTelemetryOcr(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.TryAddSingleton(OcrTelemetry.ActivitySource);
            services.TryAddSingleton(OcrTelemetry.Meter);
            return services;
        }
    }
}