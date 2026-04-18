using tesseract_sharp.Loader;
using tesseract_sharp.Interop;

namespace tesseract_sharp
{
    /// <summary>
    /// Default OCR engine implementation backed by Tesseract.
    /// </summary>
    public sealed class OcrEngine : IOcrEngine
    {
        private IntPtr _apiHandle;
        private bool _disposed;

        /// <summary>
        /// Creates a new OCR engine with the specified options.
        /// </summary>
        /// <param name="options">OCR configuration options.</param>
        /// <exception cref="OcrException">Thrown when the native engine cannot be initialized.</exception>
        public OcrEngine(OcrOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            TesseractNativeLoader.EnsureLoaded(typeof(NativeMethods).Assembly);

            _apiHandle = NativeMethods.TessBaseApiCreate();
            if (_apiHandle == IntPtr.Zero)
                throw new OcrException("Failed to create the native Tesseract instance.");

            string language = string.IsNullOrWhiteSpace(options.Language) ? "eng" : options.Language;
            string tessdataPath = TessdataLocator.ResolveTessdataPath(options.TessdataPath, language, options.AllowDownload);

            try
            {
                int initResult = options.EngineMode == EngineMode.Default
                    ? NativeMethods.TessBaseApiInit3(_apiHandle, tessdataPath, language)
                    : NativeMethods.TessBaseApiInit2(_apiHandle, tessdataPath, language, (int)options.EngineMode);

                if (initResult != 0)
                    throw new OcrException($"Tesseract initialization failed for language '{language}'.");

                NativeMethods.TessBaseApiSetPageSegMode(_apiHandle, (int)options.PageSegMode);
            }
            catch
            {
                NativeMethods.TessBaseApiDelete(_apiHandle);
                _apiHandle = IntPtr.Zero;
                throw;
            }
        }

        /// <summary>
        /// Reads text from an image file using the configured engine.
        /// </summary>
        /// <param name="imagePath">Path to the input image.</param>
        /// <returns>The OCR result.</returns>
        /// <exception cref="ArgumentException">Thrown when the image path is empty.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the image file does not exist.</exception>
        /// <exception cref="OcrException">Thrown when OCR processing fails.</exception>
        public OcrResult Read(string imagePath)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(imagePath))
                throw new ArgumentException("Image path is required.", nameof(imagePath));

            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found.", imagePath);

            IntPtr pix = NativeMethods.PixRead(imagePath);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            return ReadInternal(pix);
        }

        /// <summary>
        /// Reads text from an image stream using the configured engine.
        /// </summary>
        /// <param name="imageStream">Stream containing image data.</param>
        /// <returns>The OCR result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the stream is null.</exception>
        /// <exception cref="OcrException">Thrown when OCR processing fails.</exception>
        public OcrResult Read(Stream imageStream)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);

            byte[] buffer = ReadAllBytes(imageStream);
            if (buffer.Length == 0)
                throw new OcrException("Image stream is empty.");

            IntPtr pix = NativeMethods.PixReadMem(buffer, (nuint)buffer.Length);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            return ReadInternal(pix);
        }

        private OcrResult ReadInternal(IntPtr pix)
        {
            try
            {
                NativeMethods.TessBaseApiSetImage2(_apiHandle, pix);

                IntPtr textPtr = NativeMethods.TessBaseApiGetUtf8Text(_apiHandle);
                if (textPtr == IntPtr.Zero)
                    throw new OcrException("Tesseract returned no text.");

                try
                {
                    string text = NativeMethods.PtrToUtf8String(textPtr);
                    float confidence = NativeMethods.TessBaseApiMeanTextConf(_apiHandle);

                    return new OcrResult
                    {
                        Text = text,
                        Confidence = confidence
                    };
                }
                finally
                {
                    NativeMethods.TessDeleteText(textPtr);
                }
            }
            finally
            {
                IntPtr pixRef = pix;
                NativeMethods.PixDestroy(ref pixRef);
            }
        }

        private static byte[] ReadAllBytes(Stream input)
        {
            if (input is MemoryStream memoryStream && memoryStream.TryGetBuffer(out ArraySegment<byte> segment))
            {
                if (segment.Offset == 0 && segment.Count == segment.Array!.Length)
                    return segment.Array;

                byte[] slice = new byte[segment.Count];
                Buffer.BlockCopy(segment.Array!, segment.Offset, slice, 0, segment.Count);
                return slice;
            }

            using var ms = new MemoryStream();
            input.CopyTo(ms);
            return ms.ToArray();
        }

        /// <summary>
        /// Releases native resources.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            if (_apiHandle != IntPtr.Zero)
            {
                NativeMethods.TessBaseApiDelete(_apiHandle);
                _apiHandle = IntPtr.Zero;
            }

            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
