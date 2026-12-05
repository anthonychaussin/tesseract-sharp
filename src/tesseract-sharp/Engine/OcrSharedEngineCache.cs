using System.Collections.Concurrent;
using System.Text;

namespace tesseract_sharp
{
    /// <summary>
    /// Process-wide pools of warm <see cref="OcrEngine"/> instances keyed by init fingerprint.
    /// </summary>
    /// <remarks>
    /// Used by the static <see cref="Ocr"/> façade so repeated <c>Read*</c> calls reuse a hot engine
    /// instead of paying <c>TessBaseAPIInit</c> every time. Call <see cref="Clear"/> in tests or
    /// when unloading language packs.
    /// </remarks>
    public static class OcrSharedEngineCache
    {
        private static readonly ConcurrentDictionary<string, Lazy<OcrEnginePool>> Pools = new(StringComparer.Ordinal);

        /// <summary>
        /// Rents a warm engine for the given options (init-compatible fingerprint).
        /// Caller must dispose the lease.
        /// </summary>
        public static OcrEngineLease Rent(OcrOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            string key = Fingerprint(options);
            Lazy<OcrEnginePool> lazy = Pools.GetOrAdd(
                key,
                static (_, opts) => new Lazy<OcrEnginePool>(
                    () => new OcrEnginePool(CloneForPool(opts), Math.Max(1, Environment.ProcessorCount)),
                    LazyThreadSafetyMode.ExecutionAndPublication),
                options);

            return lazy.Value.RentLease();
        }

        /// <summary>
        /// Number of distinct init fingerprints currently pooled.
        /// </summary>
        public static int PoolCount => Pools.Count;

        /// <summary>
        /// Disposes every pooled engine. Safe to call multiple times.
        /// </summary>
        public static void Clear()
        {
            foreach (KeyValuePair<string, Lazy<OcrEnginePool>> pair in Pools)
            {
                if (Pools.TryRemove(pair.Key, out Lazy<OcrEnginePool>? lazy) && lazy.IsValueCreated)
                    lazy.Value.Dispose();
            }
        }

        /// <summary>
        /// Builds a stable key for options that affect engine initialization.
        /// Per-call settings (layout flags, preprocess, region, confidence) are applied at read time.
        /// </summary>
        internal static string Fingerprint(OcrOptions o)
        {
            var sb = new StringBuilder(128);
            sb.Append(o.Language ?? string.Empty).Append('|')
              .Append(o.TessdataPath ?? string.Empty).Append('|')
              .Append((int)o.TessdataKind).Append('|')
              .Append((int)o.PageSegMode).Append('|')
              .Append((int)o.EngineMode).Append('|')
              .Append(o.AllowDownload ? '1' : '0').Append('|')
              .Append(o.AutoColumns ? '1' : '0').Append('|')
              .Append(o.EstimateFontAttributes ? '1' : '0').Append('|')
              .Append(o.UserWordsPath ?? string.Empty).Append('|')
              .Append(o.UserPatternsPath ?? string.Empty).Append('|');

            if (o.Variables is { Count: > 0 })
            {
                foreach (KeyValuePair<string, string> kv in o.Variables.OrderBy(static x => x.Key, StringComparer.Ordinal))
                {
                    sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
                }
            }

            return sb.ToString();
        }

        private static OcrOptions CloneForPool(OcrOptions source)
        {
            // Engines keep these init options; session overrides supply layout/preprocess per call.
            return new OcrOptions
            {
                Language = source.Language,
                TessdataPath = source.TessdataPath,
                TessdataKind = source.TessdataKind,
                PageSegMode = source.PageSegMode,
                EngineMode = source.EngineMode,
                AllowDownload = source.AllowDownload,
                AutoColumns = source.AutoColumns,
                EstimateFontAttributes = source.EstimateFontAttributes,
                Variables = source.Variables,
                UserWordsPath = source.UserWordsPath,
                UserPatternsPath = source.UserPatternsPath,
                InputPolicy = source.InputPolicy
            };
        }
    }
}
