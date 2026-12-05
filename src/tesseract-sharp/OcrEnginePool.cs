using System.Collections.Concurrent;

namespace tesseract_sharp
{
    /// <summary>
    /// Pool of reusable <see cref="OcrEngine"/> instances.
    /// </summary>
    /// <remarks>
    /// A rented engine must be used by a single thread at a time. Return it when done.
    /// </remarks>
    public sealed class OcrEnginePool : IDisposable
    {
        private readonly ConcurrentBag<OcrEngine> _engines = new();
        private readonly OcrOptions _options;
        private readonly int _maxSize;
        private int _created;
        private bool _disposed;

        /// <summary>
        /// Creates a pool with the given maximum size and engine options.
        /// </summary>
        public OcrEnginePool(OcrOptions? options = null, int maxSize = 4)
        {
            if (maxSize < 1)
                throw new ArgumentOutOfRangeException(nameof(maxSize), "Pool size must be at least 1.");

            _options = options ?? new OcrOptions();
            _maxSize = maxSize;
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

            if (_engines.TryTake(out OcrEngine? engine))
                return engine;

            while (true)
            {
                int created = Volatile.Read(ref _created);
                if (created >= _maxSize)
                {
                    // Wait briefly for a return when at capacity.
                    if (_engines.TryTake(out engine))
                        return engine;

                    SpinWait.SpinUntil(() => _engines.Count > 0 || _disposed, 50);
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_engines.TryTake(out engine))
                        return engine;
                    continue;
                }

                if (Interlocked.CompareExchange(ref _created, created + 1, created) == created)
                    return new OcrEngine(_options);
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
        }

        /// <summary>
        /// Rents an engine as a disposable lease that returns on dispose.
        /// </summary>
        public Lease RentLease() => new(this, Rent());

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            while (_engines.TryTake(out OcrEngine? engine))
                engine.Dispose();
        }

        /// <summary>
        /// Disposable lease that returns the engine to the pool.
        /// </summary>
        public readonly struct Lease : IDisposable
        {
            private readonly OcrEnginePool _pool;
            private readonly OcrEngine _engine;

            internal Lease(OcrEnginePool pool, OcrEngine engine)
            {
                _pool = pool;
                _engine = engine;
            }

            /// <summary>
            /// The rented engine.
            /// </summary>
            public OcrEngine Engine => _engine;

            /// <inheritdoc />
            public void Dispose() => _pool.Return(_engine);
        }
    }
}
