using System.Collections.Concurrent;

namespace tesseract_sharp
{
    /// <summary>
    /// Pool of reusable <see cref="OcrEngine"/> instances.
    /// </summary>
    /// <remarks>
    /// A rented engine must be used by a single thread at a time. Return it when done.
    /// Waiting uses <see cref="SemaphoreSlim"/> (no busy spin) to avoid burning CPU under load.
    /// Default size follows <see cref="Environment.ProcessorCount"/>.
    /// </remarks>
    public sealed class OcrEnginePool : IDisposable
    {
        private readonly ConcurrentBag<OcrEngine> _engines = new();
        private readonly SemaphoreSlim _available;
        private readonly OcrOptions _options;
        private readonly int _maxSize;
        private int _created;
        private bool _disposed;

        /// <summary>
        /// Creates a pool with the given maximum size and engine options.
        /// </summary>
        /// <param name="options">Engine options applied to every pooled instance.</param>
        /// <param name="maxSize">
        /// Maximum engines to create. When null, uses <see cref="Environment.ProcessorCount"/> (minimum 1).
        /// </param>
        public OcrEnginePool(OcrOptions? options = null, int? maxSize = null)
        {
            int size = maxSize ?? Math.Max(1, Environment.ProcessorCount);
            if (size < 1)
                throw new ArgumentOutOfRangeException(nameof(maxSize), "Pool size must be at least 1.");

            _options = options ?? new OcrOptions();
            _maxSize = size;
            _available = new SemaphoreSlim(size, size);
        }

        /// <summary>
        /// Maximum number of engines the pool may create.
        /// </summary>
        public int MaxSize => _maxSize;

        /// <summary>
        /// Number of engines currently created.
        /// </summary>
        public int CreatedCount => Volatile.Read(ref _created);

        /// <summary>
        /// Rents an engine. Caller must <see cref="Return"/> it (or dispose the lease).
        /// </summary>
        public OcrEngine Rent()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _available.Wait();
            ObjectDisposedException.ThrowIf(_disposed, this);

            try
            {
                if (_engines.TryTake(out OcrEngine? engine))
                    return engine;

                while (true)
                {
                    int created = Volatile.Read(ref _created);
                    if (created >= _maxSize)
                    {
                        if (_engines.TryTake(out engine))
                            return engine;

                        Thread.Yield();
                        if (_engines.TryTake(out engine))
                            return engine;
                        continue;
                    }

                    if (Interlocked.CompareExchange(ref _created, created + 1, created) == created)
                        return new OcrEngine(_options);
                }
            }
            catch
            {
                _available.Release();
                throw;
            }
        }

        /// <summary>
        /// Returns an engine to the pool after clearing recognition state.
        /// </summary>
        public void Return(OcrEngine engine)
        {
            ArgumentNullException.ThrowIfNull(engine);
            ObjectDisposedException.ThrowIf(_disposed, this);

            engine.ResetForReuse();
            _engines.Add(engine);
            _available.Release();
        }

        /// <summary>
        /// Rents an engine as a disposable lease that returns on dispose.
        /// </summary>
        public OcrEngineLease RentLease() => new(this, Rent());

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _available.Dispose();
            while (_engines.TryTake(out OcrEngine? engine))
                engine.Dispose();
        }
    }
}
