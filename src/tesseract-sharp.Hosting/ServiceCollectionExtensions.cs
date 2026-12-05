using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using tesseract_sharp.Core;

namespace tesseract_sharp.Hosting
{
    /// <summary>
    /// DI registration helpers for Tesseract OCR.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers <see cref="OcrOptions"/>, a singleton <see cref="OcrEnginePool"/>, and transient <see cref="IOcrEngine"/> factory.
        /// </summary>
        /// <remarks>
        /// A rented / resolved <see cref="IOcrEngine"/> is not thread-safe. Prefer renting from the pool for parallel work.
        /// </remarks>
        public static IServiceCollection AddTesseractOcr(this IServiceCollection services, Action<OcrOptions>? configure = null)
            => AddTesseractOcr(services, poolSize: Math.Max(1, Environment.ProcessorCount), configure);

        /// <summary>
        /// Registers OCR services with an explicit pool size.
        /// </summary>
        public static IServiceCollection AddTesseractOcr(
            this IServiceCollection services,
            int poolSize,
            Action<OcrOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            if (poolSize < 1)
                throw new ArgumentOutOfRangeException(nameof(poolSize));

            services.AddOptions<OcrOptions>();
            if (configure is not null)
                services.Configure(configure);

            services.TryAddSingleton(sp =>
            {
                OcrOptions options = sp.GetRequiredService<IOptions<OcrOptions>>().Value;
                return new OcrEnginePool(options, poolSize);
            });

            services.TryAddTransient<IOcrEngine>(sp =>
            {
                OcrOptions options = sp.GetRequiredService<IOptions<OcrOptions>>().Value;
                IEnumerable<IOcrPostProcessor> processors = sp.GetServices<IOcrPostProcessor>();
                if (processors.Any())
                {
                    options = options.With();
                    options.PostProcessors = [.. processors];
                }

                return new OcrEngine(options);
            });

            return services;
        }

        /// <summary>
        /// Registers an <see cref="IOcrPostProcessor"/> that is attached to engines created via DI.
        /// </summary>
        /// <typeparam name="TProcessor">Post-processor implementation.</typeparam>
        /// <param name="services">Service collection.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <remarks>
        /// All registered processors are copied onto <see cref="OcrOptions.PostProcessors"/> when resolving <see cref="IOcrEngine"/>.
        /// </remarks>
        public static IServiceCollection AddOcrPostProcessor<TProcessor>(this IServiceCollection services)
            where TProcessor : class, IOcrPostProcessor
        {
            ArgumentNullException.ThrowIfNull(services);
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IOcrPostProcessor, TProcessor>());
            return services;
        }
    }
}
