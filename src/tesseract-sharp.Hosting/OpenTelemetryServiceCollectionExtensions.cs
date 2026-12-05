using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace tesseract_sharp.Hosting
{
    /// <summary>
    /// DI helpers that expose OCR OpenTelemetry instrumentation names to the host.
    /// </summary>
    public static class OpenTelemetryServiceCollectionExtensions
    {
        /// <summary>
        /// Registers <see cref="OcrTelemetry.ActivitySource"/> and <see cref="OcrTelemetry.Meter"/> as singletons.
        /// </summary>
        /// <remarks>
        /// Wire <see cref="OcrTelemetry.ActivitySourceName"/> / <see cref="OcrTelemetry.MeterName"/>
        /// into your OpenTelemetry builder (<c>AddSource</c> / <c>AddMeter</c>) so exporters receive OCR spans/metrics.
        /// </remarks>
        /// <param name="services">Service collection.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddOpenTelemetryOcr(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.TryAddSingleton(OcrTelemetry.ActivitySource);
            services.TryAddSingleton(OcrTelemetry.Meter);
            return services;
        }
    }
}
