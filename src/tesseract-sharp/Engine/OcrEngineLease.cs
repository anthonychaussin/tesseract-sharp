namespace tesseract_sharp
{
    /// <summary>
    /// Disposable lease that returns an <see cref="OcrEngine"/> to its <see cref="OcrEnginePool"/>.
    /// </summary>
    public readonly struct OcrEngineLease : IDisposable
    {
        private readonly OcrEnginePool _pool;
        private readonly OcrEngine _engine;

        internal OcrEngineLease(OcrEnginePool pool, OcrEngine engine)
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
