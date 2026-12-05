using tesseract_sharp.Loader;
using tesseract_sharp.Interop;

namespace tesseract_sharp
{
    /// <summary>
    /// Default OCR engine implementation backed by Tesseract.
    /// </summary>
    /// <remarks>
    /// Instances are not thread-safe. Create one engine per concurrent worker.
    /// </remarks>
    public sealed class OcrEngine : IOcrEngine
    {
        private readonly OcrOptions _options;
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
            _options = options;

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
                ApplyEngineVariables();
            }
            catch
            {
                NativeMethods.TessBaseApiDelete(_apiHandle);
                _apiHandle = IntPtr.Zero;
                throw;
            }
        }

        /// <inheritdoc />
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

            return ReadInternal(pix, _options.Region);
        }

        /// <inheritdoc />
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

            return ReadInternal(pix, _options.Region);
        }

        /// <summary>
        /// Reads text from a region of an image file.
        /// </summary>
        public OcrResult ReadRegion(string imagePath, OcrRect region)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(imagePath))
                throw new ArgumentException("Image path is required.", nameof(imagePath));

            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found.", imagePath);

            IntPtr pix = NativeMethods.PixRead(imagePath);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            return ReadInternal(pix, region);
        }

        /// <summary>
        /// Reads text from a region of an image stream.
        /// </summary>
        public OcrResult ReadRegion(Stream imageStream, OcrRect region)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);

            byte[] buffer = ReadAllBytes(imageStream);
            if (buffer.Length == 0)
                throw new OcrException("Image stream is empty.");

            IntPtr pix = NativeMethods.PixReadMem(buffer, (nuint)buffer.Length);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            return ReadInternal(pix, region);
        }

        /// <inheritdoc />
        public Task<OcrResult> ReadAsync(string imagePath, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Read(imagePath);
            }, cancellationToken);
        }

        /// <inheritdoc />
        public Task<OcrResult> ReadAsync(Stream imageStream, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Buffer stream on the calling thread so the background task owns the bytes.
            byte[] buffer = ReadAllBytes(imageStream);
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var ms = new MemoryStream(buffer, writable: false);
                return Read(ms);
            }, cancellationToken);
        }

        /// <inheritdoc />
        public OcrTable ReadTable(string imagePath)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(imagePath))
                throw new ArgumentException("Image path is required.", nameof(imagePath));
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found.", imagePath);

            IntPtr pix = NativeMethods.PixRead(imagePath);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            return ReadTableInternal(pix);
        }

        /// <inheritdoc />
        public OcrTable ReadTable(Stream imageStream)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);

            byte[] buffer = ReadAllBytes(imageStream);
            if (buffer.Length == 0)
                throw new OcrException("Image stream is empty.");

            IntPtr pix = NativeMethods.PixReadMem(buffer, (nuint)buffer.Length);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            return ReadTableInternal(pix);
        }

        /// <summary>
        /// Writes a searchable PDF for the given image using the native PDF renderer.
        /// </summary>
        /// <param name="imagePath">Input image path.</param>
        /// <param name="pdfPath">Output PDF path (with or without <c>.pdf</c>).</param>
        public void WriteSearchablePdf(string imagePath, string pdfPath)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(imagePath))
                throw new ArgumentException("Image path is required.", nameof(imagePath));
            if (string.IsNullOrWhiteSpace(pdfPath))
                throw new ArgumentException("PDF path is required.", nameof(pdfPath));
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found.", imagePath);

            string outputBase = StripExtension(pdfPath, ".pdf");
            string? dataPath = GetDataPath();
            if (string.IsNullOrWhiteSpace(dataPath))
                throw new OcrException("Tesseract datapath is unavailable.");

            IntPtr renderer = NativeMethods.TessPdfRendererCreate(outputBase, dataPath, textOnly: false);
            if (renderer == IntPtr.Zero)
                throw new OcrException("Failed to create the PDF renderer.");

            try
            {
                if (!NativeMethods.TessBaseApiProcessPages(_apiHandle, imagePath, null, 0, renderer))
                    throw new OcrException("Failed to write searchable PDF.");
            }
            finally
            {
                NativeMethods.TessDeleteResultRenderer(renderer);
            }
        }

        /// <summary>
        /// Writes ALTO XML for the given image to a file.
        /// </summary>
        public void WriteAlto(string imagePath, string outputPath)
        {
            OcrResult result = ReadWithExport(imagePath, includeAlto: true, includePageXml: false);
            File.WriteAllText(outputPath, result.Alto ?? string.Empty);
        }

        /// <summary>
        /// Writes PAGE XML for the given image to a file.
        /// </summary>
        public void WritePageXml(string imagePath, string outputPath)
        {
            OcrResult result = ReadWithExport(imagePath, includeAlto: false, includePageXml: true);
            File.WriteAllText(outputPath, result.PageXml ?? string.Empty);
        }

        private OcrTable ReadTableInternal(IntPtr pix)
        {
            try
            {
                NativeMethods.TessBaseApiSetImage2(_apiHandle, pix);
                ApplyRegion(_options.Region);

                IntPtr textPtr = NativeMethods.TessBaseApiGetUtf8Text(_apiHandle);
                if (textPtr == IntPtr.Zero)
                    throw new OcrException("Tesseract returned no text.");

                try
                {
                    return OcrTableBuilder.Build(CollectWords());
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

        private OcrResult ReadWithExport(string imagePath, bool includeAlto, bool includePageXml)
        {
            // When export flags are already set, a normal Read is enough.
            if ((!includeAlto || _options.IncludeAlto) && (!includePageXml || _options.IncludePageXml))
                return Read(imagePath);

            // Engine options are immutable; re-recognize and fetch export strings directly.
            if (string.IsNullOrWhiteSpace(imagePath))
                throw new ArgumentException("Image path is required.", nameof(imagePath));
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found.", imagePath);

            IntPtr pix = NativeMethods.PixRead(imagePath);
            if (pix == IntPtr.Zero)
                throw new OcrException("Failed to load the image via Leptonica.");

            try
            {
                NativeMethods.TessBaseApiSetImage2(_apiHandle, pix);
                ApplyRegion(_options.Region);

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
                        Confidence = confidence,
                        Alto = includeAlto ? ReadAlto() : null,
                        PageXml = includePageXml ? ReadPageXml() : null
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

        private void ApplyEngineVariables()
        {
            // Only set when enabled: these vars were added in Tesseract 5.5.5 and
            // default to off, so skipping keeps older runtimes working.
            if (_options.AutoColumns)
                SetRequiredVariable("textord_auto_columns", "1");

            if (_options.EstimateFontAttributes)
                SetRequiredVariable("lstm_font_attributes", "1");

            if (_options.Variables is null)
                return;

            foreach ((string name, string value) in _options.Variables)
            {
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                SetRequiredVariable(name, value ?? string.Empty);
            }
        }

        private void SetRequiredVariable(string name, string value)
        {
            if (!NativeMethods.TessBaseApiSetVariable(_apiHandle, name, value))
                throw new OcrException(
                    $"Failed to set Tesseract variable '{name}'. Native runtime may be older than 5.5.5 or the name is unknown.");
        }

        private OcrResult ReadInternal(IntPtr pix, OcrRect? region)
        {
            try
            {
                NativeMethods.TessBaseApiSetImage2(_apiHandle, pix);
                ApplyRegion(region);

                IntPtr textPtr = NativeMethods.TessBaseApiGetUtf8Text(_apiHandle);
                if (textPtr == IntPtr.Zero)
                    throw new OcrException("Tesseract returned no text.");

                try
                {
                    string text = NativeMethods.PtrToUtf8String(textPtr);
                    float confidence = NativeMethods.TessBaseApiMeanTextConf(_apiHandle);
                    bool collectWords = _options.IncludeWords || _options.EstimateFontAttributes;

                    return new OcrResult
                    {
                        Text = text,
                        Confidence = confidence,
                        Words = collectWords ? CollectWords() : null,
                        Lines = _options.IncludeLines ? CollectLines() : null,
                        Paragraphs = _options.IncludeParagraphs ? CollectParagraphs() : null,
                        Blocks = _options.IncludeBlocks ? CollectBlocks() : null,
                        Hocr = _options.IncludeHocr ? ReadHocr() : null,
                        Alto = _options.IncludeAlto ? ReadAlto() : null,
                        PageXml = _options.IncludePageXml ? ReadPageXml() : null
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

        private void ApplyRegion(OcrRect? region)
        {
            if (region is null)
                return;

            OcrRect r = region.Value;
            NativeMethods.TessBaseApiSetRectangle(_apiHandle, r.Left, r.Top, r.Width, r.Height);
        }

        private string ReadHocr() => ReadExportText(NativeMethods.TessBaseApiGetHocrText);

        private string ReadAlto() => ReadExportText(NativeMethods.TessBaseApiGetAltoText);

        private string ReadPageXml() => ReadExportText(NativeMethods.TessBaseApiGetPageText);

        private string ReadExportText(Func<IntPtr, int, IntPtr> getter)
        {
            IntPtr ptr = getter(_apiHandle, 0);
            if (ptr == IntPtr.Zero)
                return string.Empty;

            try
            {
                return NativeMethods.PtrToUtf8String(ptr);
            }
            finally
            {
                NativeMethods.TessDeleteText(ptr);
            }
        }

        private IReadOnlyList<OcrWord> CollectWords()
        {
            IntPtr iterator = NativeMethods.TessBaseApiGetIterator(_apiHandle);
            if (iterator == IntPtr.Zero)
                return Array.Empty<OcrWord>();

            var words = new List<OcrWord>();
            int wordLevel = (int)PageIteratorLevel.Word;

            try
            {
                do
                {
                    IntPtr wordPtr = NativeMethods.TessResultIteratorGetUtf8Text(iterator, wordLevel);
                    string wordText = string.Empty;
                    if (wordPtr != IntPtr.Zero)
                    {
                        try
                        {
                            wordText = NativeMethods.PtrToUtf8String(wordPtr).Trim();
                        }
                        finally
                        {
                            NativeMethods.TessDeleteText(wordPtr);
                        }
                    }

                    if (wordText.Length == 0)
                        continue;

                    float confidence = NativeMethods.TessResultIteratorConfidence(iterator, wordLevel);

                    int left = 0, top = 0, right = 0, bottom = 0;
                    IntPtr pageIterator = NativeMethods.TessResultIteratorGetPageIterator(iterator);
                    if (pageIterator != IntPtr.Zero)
                    {
                        NativeMethods.TessPageIteratorBoundingBox(
                            pageIterator,
                            wordLevel,
                            out left,
                            out top,
                            out right,
                            out bottom);
                    }

                    OcrFontAttributes? fontAttributes = null;
                    if (_options.EstimateFontAttributes)
                    {
                        NativeMethods.TessResultIteratorWordFontAttributes(
                            iterator,
                            out int isBold,
                            out int isItalic,
                            out int isUnderlined,
                            out int isMonospace,
                            out int isSerif,
                            out int isSmallCaps,
                            out int pointSize,
                            out _);

                        fontAttributes = new OcrFontAttributes
                        {
                            IsBold = isBold != 0,
                            IsItalic = isItalic != 0,
                            IsUnderlined = isUnderlined != 0,
                            IsMonospace = isMonospace != 0,
                            IsSerif = isSerif != 0,
                            IsSmallCaps = isSmallCaps != 0,
                            PointSize = pointSize
                        };
                    }

                    words.Add(new OcrWord
                    {
                        Text = wordText,
                        Confidence = confidence,
                        Left = left,
                        Top = top,
                        Right = right,
                        Bottom = bottom,
                        FontAttributes = fontAttributes
                    });
                }
                while (NativeMethods.TessResultIteratorNext(iterator, wordLevel));
            }
            finally
            {
                NativeMethods.TessResultIteratorDelete(iterator);
            }

            return words;
        }

        private IReadOnlyList<OcrLine> CollectLines()
            => CollectSpans(PageIteratorLevel.TextLine)
                .Where(s => s.Text.Length > 0)
                .Select(s => new OcrLine
                {
                    Text = s.Text,
                    Confidence = s.Confidence,
                    Left = s.Left,
                    Top = s.Top,
                    Right = s.Right,
                    Bottom = s.Bottom
                })
                .ToList();

        private IReadOnlyList<OcrParagraph> CollectParagraphs()
            => CollectSpans(PageIteratorLevel.Paragraph)
                .Where(s => s.Text.Length > 0)
                .Select(s => new OcrParagraph
                {
                    Text = s.Text,
                    Confidence = s.Confidence,
                    Left = s.Left,
                    Top = s.Top,
                    Right = s.Right,
                    Bottom = s.Bottom
                })
                .ToList();

        private IReadOnlyList<OcrBlock> CollectBlocks()
            => CollectSpans(PageIteratorLevel.Block)
                .Where(s => s.Text.Length > 0)
                .Select(s => new OcrBlock
                {
                    Text = s.Text,
                    Confidence = s.Confidence,
                    Left = s.Left,
                    Top = s.Top,
                    Right = s.Right,
                    Bottom = s.Bottom
                })
                .ToList();

        private IReadOnlyList<LayoutSpan> CollectSpans(PageIteratorLevel level)
        {
            IntPtr iterator = NativeMethods.TessBaseApiGetIterator(_apiHandle);
            if (iterator == IntPtr.Zero)
                return Array.Empty<LayoutSpan>();

            var spans = new List<LayoutSpan>();
            int levelValue = (int)level;

            try
            {
                do
                {
                    IntPtr textPtr = NativeMethods.TessResultIteratorGetUtf8Text(iterator, levelValue);
                    string text = string.Empty;
                    if (textPtr != IntPtr.Zero)
                    {
                        try
                        {
                            text = NativeMethods.PtrToUtf8String(textPtr).Trim();
                        }
                        finally
                        {
                            NativeMethods.TessDeleteText(textPtr);
                        }
                    }

                    float confidence = NativeMethods.TessResultIteratorConfidence(iterator, levelValue);

                    int left = 0, top = 0, right = 0, bottom = 0;
                    IntPtr pageIterator = NativeMethods.TessResultIteratorGetPageIterator(iterator);
                    if (pageIterator != IntPtr.Zero)
                    {
                        NativeMethods.TessPageIteratorBoundingBox(
                            pageIterator,
                            levelValue,
                            out left,
                            out top,
                            out right,
                            out bottom);
                    }

                    spans.Add(new LayoutSpan(text, confidence, left, top, right, bottom));
                }
                while (NativeMethods.TessResultIteratorNext(iterator, levelValue));
            }
            finally
            {
                NativeMethods.TessResultIteratorDelete(iterator);
            }

            return spans;
        }

        private string? GetDataPath()
        {
            IntPtr ptr = NativeMethods.TessBaseApiGetDatapath(_apiHandle);
            if (ptr == IntPtr.Zero)
                return null;
            return NativeMethods.PtrToUtf8String(ptr);
        }

        private static string StripExtension(string path, string extension)
        {
            if (path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return path[..^extension.Length];
            return path;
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

        private readonly record struct LayoutSpan(
            string Text,
            float Confidence,
            int Left,
            int Top,
            int Right,
            int Bottom);
    }
}
