using System.Text;
using System.Text.RegularExpressions;
using tesseract_sharp.Interop;
using tesseract_sharp.Loader;

namespace tesseract_sharp
{
    /// <summary>
    /// Default OCR engine implementation backed by Tesseract.
    /// </summary>
    /// <remarks>
    /// Instances are not thread-safe. Create one engine per concurrent worker, or rent from <see cref="OcrEnginePool"/>.
    /// </remarks>
    public sealed class OcrEngine : IOcrEngine
    {
        private static readonly Regex OsdScriptRegex = new(@"Script:\s*(\S+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex OsdOrientRegex = new(@"Orientation in degrees:\s*(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly OcrOptions _options;
        private IntPtr _apiHandle;
        private bool _disposed;

        /// <summary>
        /// Creates a new OCR engine with the specified options.
        /// </summary>
        public OcrEngine(OcrOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            _options = options;

            TesseractNativeLoader.EnsureLoaded(typeof(NativeMethods).Assembly);

            _apiHandle = NativeMethods.TessBaseApiCreate();
            if (_apiHandle == IntPtr.Zero)
                throw new OcrException("Failed to create the native Tesseract instance.");

            try
            {
                InitLanguage(options.Language);
            }
            catch
            {
                NativeMethods.TessBaseApiDelete(_apiHandle);
                _apiHandle = IntPtr.Zero;
                throw;
            }
        }

        /// <summary>
        /// Options used to construct this engine.
        /// </summary>
        public OcrOptions Options => _options;

        /// <summary>
        /// Clears recognition results and the adaptive classifier so the engine can be reused
        /// for another page/document without re-init.
        /// </summary>
        public void ResetForReuse()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            NativeMethods.TessBaseApiClear(_apiHandle);
            NativeMethods.TessBaseApiClearAdaptiveClassifier(_apiHandle);
        }

        /// <inheritdoc />
        public OcrResult Read(string imagePath)
            => Read(imagePath, sessionOptions: null, progress: null, cancellationToken: default);

        /// <summary>
        /// Reads an image file with optional progress and cancellation.
        /// </summary>
        public OcrResult Read(string imagePath, IProgress<OcrProgress>? progress, CancellationToken cancellationToken = default)
            => Read(imagePath, sessionOptions: null, progress, cancellationToken);

        /// <summary>
        /// Reads an image file, optionally overriding per-call options (layout, preprocess, region)
        /// while keeping the warm native engine.
        /// </summary>
        public OcrResult Read(
            string imagePath,
            OcrOptions? sessionOptions,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            OcrOptions options = sessionOptions ?? _options;
            IntPtr pix = LoadPixFromPath(imagePath, options);
            return ReadInternal(pix, options.Region, progress, cancellationToken, page: 0, destroyPix: true, options);
        }

        /// <inheritdoc />
        public OcrResult Read(Stream imageStream)
            => Read(imageStream, sessionOptions: null, progress: null, cancellationToken: default);

        /// <summary>
        /// Reads an image stream with optional progress and cancellation.
        /// </summary>
        public OcrResult Read(Stream imageStream, IProgress<OcrProgress>? progress, CancellationToken cancellationToken = default)
            => Read(imageStream, sessionOptions: null, progress, cancellationToken);

        /// <summary>
        /// Reads an image stream with optional per-call option overrides on a warm engine.
        /// </summary>
        public OcrResult Read(
            Stream imageStream,
            OcrOptions? sessionOptions,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);
            OcrOptions options = sessionOptions ?? _options;
            IntPtr pix = LoadPixFromStream(imageStream, options);
            return ReadInternal(pix, options.Region, progress, cancellationToken, page: 0, destroyPix: true, options);
        }

        /// <summary>
        /// OCRs many image files sequentially on this warm engine (reset between pages).
        /// </summary>
        public IReadOnlyList<OcrResult> ReadMany(
            IEnumerable<string> imagePaths,
            OcrOptions? sessionOptions = null,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imagePaths);

            string[] paths = imagePaths as string[] ?? [.. imagePaths];
            var results = new List<OcrResult>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(new OcrProgress { Page = i, Percent = paths.Length == 0 ? 100 : (i * 100) / paths.Length });
                results.Add(Read(paths[i], sessionOptions, progress: null, cancellationToken));
            }

            return results;
        }

        /// <summary>
        /// Reads text from a region of an image file.
        /// </summary>
        public OcrResult ReadRegion(string imagePath, OcrRect region)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            IntPtr pix = LoadPixFromPath(imagePath);
            return ReadInternal(pix, region, null, default, 0, destroyPix: true);
        }

        /// <summary>
        /// Reads text from a region of an image stream.
        /// </summary>
        public OcrResult ReadRegion(Stream imageStream, OcrRect region)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);
            IntPtr pix = LoadPixFromStream(imageStream);
            return ReadInternal(pix, region, null, default, 0, destroyPix: true);
        }

        /// <summary>
        /// Reads all pages from a multipage TIFF (or a single-page image) on this warm engine.
        /// </summary>
        public IReadOnlyList<OcrPageResult> ReadDocument(
            string path,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
            => [.. EnumerateDocument(path, progress, cancellationToken)];

        /// <summary>
        /// Streams multipage TIFF pages (or a single image) without buffering the whole document.
        /// Reuses this warm engine between pages.
        /// </summary>
        public IEnumerable<OcrPageResult> EnumerateDocument(
            string path,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Document path is required.", nameof(path));
            if (!File.Exists(path))
                throw new FileNotFoundException("Document file not found.", path);

            cancellationToken.ThrowIfCancellationRequested();

            if (TryEnumerateMultipageTiff(path, progress, cancellationToken, out IEnumerable<OcrPageResult>? multipage)
                && multipage is not null)
            {
                foreach (OcrPageResult page in multipage)
                    yield return page;
                yield break;
            }

            if (TryEnumerateTiffPages(path, progress, cancellationToken, out IEnumerable<OcrPageResult>? tiffPages)
                && tiffPages is not null)
            {
                bool any = false;
                foreach (OcrPageResult page in tiffPages)
                {
                    any = true;
                    yield return page;
                }

                if (any)
                    yield break;
            }

            // Single-page / non-TIFF image (including image-only formats Leptonica opens).
            OcrResult single = Read(path, progress, cancellationToken);
            yield return new OcrPageResult { PageIndex = 0, Result = single };
        }

        private bool TryEnumerateMultipageTiff(
            string path,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken,
            out IEnumerable<OcrPageResult>? pages)
        {
            pages = null;
            IntPtr pixa;
            try
            {
                pixa = NativeMethods.PixReadMultipageTiff(path);
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }

            if (pixa == IntPtr.Zero)
                return false;

            int count = NativeMethods.PixaGetCount(pixa);
            if (count <= 0)
            {
                IntPtr empty = pixa;
                NativeMethods.PixaDestroy(ref empty);
                return false;
            }

            pages = EnumeratePixa(pixa, count, progress, cancellationToken);
            return true;
        }

        private IEnumerable<OcrPageResult> EnumeratePixa(
            IntPtr pixa,
            int count,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken)
        {
            try
            {
                for (int i = 0; i < count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    IntPtr pix = NativeMethods.PixaGetPix(pixa, i, NativeMethods.L_CLONE);
                    if (pix == IntPtr.Zero)
                        throw new OcrException($"Failed to read TIFF page {i}.");

                    OcrResult result = ReadInternal(pix, _options.Region, progress, cancellationToken, page: i, destroyPix: true);
                    yield return new OcrPageResult { PageIndex = i, Result = result };
                }
            }
            finally
            {
                IntPtr pixaRef = pixa;
                NativeMethods.PixaDestroy(ref pixaRef);
            }
        }

        private bool TryEnumerateTiffPages(
            string path,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken,
            out IEnumerable<OcrPageResult>? pages)
        {
            pages = null;
            try
            {
                // Probe first page; if missing, this is not a readable multi-page TIFF via pixReadTiff.
                IntPtr first = NativeMethods.PixReadTiff(path, 0);
                if (first == IntPtr.Zero)
                    return false;
                NativeMethods.PixDestroy(ref first);
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }

            pages = EnumerateTiffPagesCore(path, progress, cancellationToken);
            return true;
        }

        private IEnumerable<OcrPageResult> EnumerateTiffPagesCore(
            string path,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken)
        {
            for (int i = 0; i < 512; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IntPtr pix = NativeMethods.PixReadTiff(path, i);
                if (pix == IntPtr.Zero)
                    yield break;

                OcrResult result = ReadInternal(pix, _options.Region, progress, cancellationToken, page: i, destroyPix: true);
                yield return new OcrPageResult { PageIndex = i, Result = result };
            }
        }

        /// <summary>
        /// Detects orientation / script / language hints via OSD.
        /// </summary>
        public OcrLanguageDetection DetectLanguage(string imagePath)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            IntPtr pix = LoadPixFromPath(imagePath);
            try
            {
                return DetectLanguageInternal(pix);
            }
            finally
            {
                IntPtr pixRef = pix;
                NativeMethods.PixDestroy(ref pixRef);
            }
        }

        /// <summary>
        /// Detects orientation / script / language hints via OSD.
        /// </summary>
        public OcrLanguageDetection DetectLanguage(Stream imageStream)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);
            IntPtr pix = LoadPixFromStream(imageStream);
            try
            {
                return DetectLanguageInternal(pix);
            }
            finally
            {
                IntPtr pixRef = pix;
                NativeMethods.PixDestroy(ref pixRef);
            }
        }

        /// <inheritdoc />
        public Task<OcrResult> ReadAsync(string imagePath, CancellationToken cancellationToken = default)
            => ReadAsync(imagePath, progress: null, cancellationToken);

        /// <summary>
        /// Asynchronously reads an image file with progress support.
        /// </summary>
        public Task<OcrResult> ReadAsync(string imagePath, IProgress<OcrProgress>? progress, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.Run(() => Read(imagePath, progress, cancellationToken), cancellationToken);
        }

        /// <inheritdoc />
        public Task<OcrResult> ReadAsync(Stream imageStream, CancellationToken cancellationToken = default)
            => ReadAsync(imageStream, progress: null, cancellationToken);

        /// <summary>
        /// Asynchronously reads an image stream with progress support.
        /// </summary>
        public Task<OcrResult> ReadAsync(Stream imageStream, IProgress<OcrProgress>? progress, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(imageStream);

            // Snapshot into a pooled buffer so the source stream can be released on the caller thread.
            byte[] rented = System.Buffers.ArrayPool<byte>.Shared.Rent(GetStreamSnapshotHint(imageStream));
            int length;
            try
            {
                length = CopyStream(imageStream, ref rented);
            }
            catch
            {
                System.Buffers.ArrayPool<byte>.Shared.Return(rented);
                throw;
            }

            return Task.Run(() =>
            {
                try
                {
                    using var ms = new MemoryStream(rented, 0, length, writable: false, publiclyVisible: true);
                    return Read(ms, progress, cancellationToken);
                }
                finally
                {
                    System.Buffers.ArrayPool<byte>.Shared.Return(rented);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a multipage document.
        /// </summary>
        public Task<IReadOnlyList<OcrPageResult>> ReadDocumentAsync(
            string path,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.Run(() => ReadDocument(path, progress, cancellationToken), cancellationToken);
        }

        /// <inheritdoc />
        public OcrTable ReadTable(string imagePath)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            IntPtr pix = LoadPixFromPath(imagePath);
            return ReadTableInternal(pix);
        }

        /// <inheritdoc />
        public OcrTable ReadTable(Stream imageStream)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);
            IntPtr pix = LoadPixFromStream(imageStream);
            return ReadTableInternal(pix);
        }

        /// <summary>
        /// Writes a searchable PDF for the given image using the native PDF renderer.
        /// </summary>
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
            OcrResult result = Read(imagePath, _options.With(includeAlto: true));
            File.WriteAllText(outputPath, result.Alto ?? string.Empty);
        }

        /// <summary>
        /// Writes PAGE XML for the given image to a file.
        /// </summary>
        public void WritePageXml(string imagePath, string outputPath)
        {
            OcrResult result = Read(imagePath, _options.With(includePageXml: true));
            File.WriteAllText(outputPath, result.PageXml ?? string.Empty);
        }

        /// <summary>
        /// Writes TSV for the given image to a file.
        /// </summary>
        public void WriteTsv(string imagePath, string outputPath)
        {
            OcrResult result = Read(imagePath, _options.With(includeTsv: true));
            File.WriteAllText(outputPath, result.Tsv ?? string.Empty);
        }

        /// <summary>
        /// Writes BOX text for the given image to a file.
        /// </summary>
        public void WriteBox(string imagePath, string outputPath)
        {
            OcrResult result = Read(imagePath, _options.With(includeBoxText: true));
            File.WriteAllText(outputPath, result.BoxText ?? string.Empty);
        }

        private void InitLanguage(string language)
        {
            string lang = string.IsNullOrWhiteSpace(language) ? "eng" : language;
            string tessdataPath = TessdataLocator.ResolveTessdataPath(
                _options.TessdataPath,
                lang,
                _options.AllowDownload,
                _options.TessdataKind);

            int initResult = _options.EngineMode == EngineMode.Default
                ? NativeMethods.TessBaseApiInit3(_apiHandle, tessdataPath, lang)
                : NativeMethods.TessBaseApiInit2(_apiHandle, tessdataPath, lang, (int)_options.EngineMode);

            if (initResult != 0)
                throw new OcrException($"Tesseract initialization failed for language '{lang}'.");

            NativeMethods.TessBaseApiSetPageSegMode(_apiHandle, (int)_options.PageSegMode);
            ApplyEngineVariables();
        }

        private OcrTable ReadTableInternal(IntPtr pix)
        {
            try
            {
                IntPtr prepared = ImagePreprocessor.Apply(pix, _options.Preprocess);
                try
                {
                    RecognizePix(prepared, _options.Region, null, default, 0);
                    return OcrTableBuilder.Build(CollectWords(_options));
                }
                finally
                {
                    if (prepared != pix && prepared != IntPtr.Zero)
                    {
                        IntPtr prep = prepared;
                        NativeMethods.PixDestroy(ref prep);
                    }
                }
            }
            finally
            {
                IntPtr pixRef = pix;
                NativeMethods.PixDestroy(ref pixRef);
            }
        }

        private OcrLanguageDetection DetectLanguageInternal(IntPtr pix)
        {
            int previousMode = (int)_options.PageSegMode;
            NativeMethods.TessBaseApiSetPageSegMode(_apiHandle, (int)PageSegMode.OsdOnly);
            try
            {
                IntPtr prepared = ImagePreprocessor.Apply(pix, _options.Preprocess);
                try
                {
                    NativeMethods.TessBaseApiSetImage2(_apiHandle, prepared);

                    string? script = null;
                    int? orientation = null;
                    if (NativeMethods.TessBaseApiDetectOrientationScript(
                            _apiHandle,
                            out int orientDeg,
                            out _,
                            out IntPtr scriptPtr,
                            out _))
                    {
                        orientation = orientDeg;
                        if (scriptPtr != IntPtr.Zero)
                            script = NativeMethods.PtrToUtf8String(scriptPtr);
                    }

                    IntPtr textPtr = NativeMethods.TessBaseApiGetUtf8Text(_apiHandle);
                    string raw = string.Empty;
                    if (textPtr != IntPtr.Zero)
                    {
                        try
                        {
                            raw = NativeMethods.PtrToUtf8String(textPtr);
                        }
                        finally
                        {
                            NativeMethods.TessDeleteText(textPtr);
                        }
                    }

                    if (script is null)
                    {
                        Match scriptMatch = OsdScriptRegex.Match(raw);
                        if (scriptMatch.Success)
                            script = scriptMatch.Groups[1].Value;
                    }

                    if (orientation is null)
                    {
                        Match orientMatch = OsdOrientRegex.Match(raw);
                        if (orientMatch.Success && int.TryParse(orientMatch.Groups[1].Value, out int deg))
                            orientation = deg;
                    }

                    string? language = MapScriptToLanguage(script);
                    return new OcrLanguageDetection
                    {
                        Language = language,
                        Script = script,
                        OrientationDegrees = orientation,
                        RawOsd = raw
                    };
                }
                finally
                {
                    if (prepared != pix && prepared != IntPtr.Zero)
                    {
                        IntPtr prep = prepared;
                        NativeMethods.PixDestroy(ref prep);
                    }
                }
            }
            finally
            {
                NativeMethods.TessBaseApiSetPageSegMode(_apiHandle, previousMode);
            }
        }

        private OcrResult ReadInternal(
            IntPtr pix,
            OcrRect? region,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken,
            int page,
            bool destroyPix,
            OcrOptions? optionsOverride = null)
        {
            OcrOptions options = optionsOverride ?? _options;
            // Warm reuse: clear previous PAGE_RES and apply session PSM without TessBaseAPIInit.
            ResetForReuse();
            NativeMethods.TessBaseApiSetPageSegMode(_apiHandle, (int)options.PageSegMode);
            try
            {
                if (options.AutoLanguage)
                {
                    OcrLanguageDetection detection = DetectLanguageInternal(pix);
                    if (!string.IsNullOrWhiteSpace(detection.Language)
                        && !string.Equals(detection.Language, options.Language, StringComparison.OrdinalIgnoreCase))
                    {
                        // Re-init is heavy; only switch when detection differs.
                        NativeMethods.TessBaseApiDelete(_apiHandle);
                        _apiHandle = NativeMethods.TessBaseApiCreate();
                        InitLanguage(detection.Language!);
                    }
                }

                IntPtr prepared = ImagePreprocessor.Apply(pix, options.Preprocess);
                try
                {
                    RecognizePix(prepared, region, progress, cancellationToken, page);
                    return BuildResult(options);
                }
                finally
                {
                    if (prepared != pix && prepared != IntPtr.Zero)
                    {
                        IntPtr prep = prepared;
                        NativeMethods.PixDestroy(ref prep);
                    }
                }
            }
            finally
            {
                if (destroyPix && pix != IntPtr.Zero)
                {
                    IntPtr pixRef = pix;
                    NativeMethods.PixDestroy(ref pixRef);
                }
            }
        }

        private void RecognizePix(
            IntPtr pix,
            OcrRect? region,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken,
            int page)
        {
            cancellationToken.ThrowIfCancellationRequested();
            NativeMethods.TessBaseApiSetImage2(_apiHandle, pix);
            ApplyRegion(region);

            if (progress is null && cancellationToken == CancellationToken.None)
            {
                int rc = NativeMethods.TessBaseApiRecognize(_apiHandle, IntPtr.Zero);
                if (rc != 0)
                    throw new OcrException("Tesseract recognition failed.");
                return;
            }

            RecognitionMonitor? monitor = null;
            try
            {
                monitor = new RecognitionMonitor(cancellationToken, progress, page);
                monitor.Activate();
                int result = NativeMethods.TessBaseApiRecognize(_apiHandle, monitor.Handle);
                cancellationToken.ThrowIfCancellationRequested();
                if (result != 0)
                    throw new OcrException("Tesseract recognition failed or was cancelled.");
            }
            catch (EntryPointNotFoundException)
            {
                // TessMonitor* exports missing — cooperative cancel only at call boundaries.
                cancellationToken.ThrowIfCancellationRequested();
                int rc = NativeMethods.TessBaseApiRecognize(_apiHandle, IntPtr.Zero);
                cancellationToken.ThrowIfCancellationRequested();
                if (rc != 0)
                    throw new OcrException("Tesseract recognition failed.");
                progress?.Report(new OcrProgress { Percent = 100, Page = page, Message = "complete" });
            }
            finally
            {
                monitor?.Dispose();
            }
        }

        private OcrResult BuildResult(OcrOptions options)
        {
            IntPtr textPtr = NativeMethods.TessBaseApiGetUtf8Text(_apiHandle);
            if (textPtr == IntPtr.Zero)
                throw new OcrException("Tesseract returned no text.");

            try
            {
                string text = NativeMethods.PtrToUtf8String(textPtr);
                float confidence = NativeMethods.TessBaseApiMeanTextConf(_apiHandle);
                bool needWords = options.IncludeWords
                    || options.EstimateFontAttributes
                    || options.MinWordConfidence is not null
                    || options.DropLowConfidenceWords;

                CollectLayout(
                    options,
                    needWords,
                    options.IncludeLines,
                    options.IncludeParagraphs,
                    options.IncludeBlocks,
                    out List<OcrWord>? words,
                    out List<OcrLine>? lines,
                    out List<OcrParagraph>? paragraphs,
                    out List<OcrBlock>? blocks);

                IReadOnlyList<OcrWord>? lowConfidence = null;
                bool isReliable = true;

                if (options.MinMeanConfidence is float minMean && confidence < minMean)
                    isReliable = false;

                if (words is not null && options.MinWordConfidence is float minWord)
                {
                    List<OcrWord>? low = null;
                    List<OcrWord>? kept = options.DropLowConfidenceWords ? OcrListPool.RentWords(words.Count) : null;

                    for (int i = 0; i < words.Count; i++)
                    {
                        OcrWord w = words[i];
                        if (w.Confidence < minWord)
                        {
                            low ??= OcrListPool.RentWords(8);
                            low.Add(w);
                        }
                        else
                        {
                            kept?.Add(w);
                        }
                    }

                    if (low is { Count: > 0 })
                    {
                        lowConfidence = low;
                        isReliable = false;
                    }
                    else
                    {
                        OcrListPool.ReturnWords(low);
                    }

                    if (kept is not null)
                    {
                        OcrListPool.ReturnWords(words);
                        words = kept;
                        text = OcrTextMath.JoinWords(words);
                    }
                }

                if (options.ApplyTextCorrection)
                    text = OcrTextCorrector.Correct(text);

                bool exposeWords = options.IncludeWords || options.EstimateFontAttributes;
                OcrResult result = new()
                {
                    Text = text,
                    Confidence = confidence,
                    IsReliable = isReliable,
                    LowConfidenceWords = lowConfidence,
                    Words = exposeWords ? words : (needWords ? words : null),
                    Lines = lines,
                    Paragraphs = paragraphs,
                    Blocks = blocks,
                    Hocr = options.IncludeHocr ? ReadHocr() : null,
                    Alto = options.IncludeAlto ? ReadAlto() : null,
                    PageXml = options.IncludePageXml ? ReadPageXml() : null,
                    Tsv = options.IncludeTsv ? ReadTsv() : null,
                    BoxText = options.IncludeBoxText ? ReadBoxText() : null,
                    LstmBoxText = options.IncludeLstmBoxText ? ReadLstmBoxText() : null
                };

                if (options.PostProcessors is { Count: > 0 })
                {
                    foreach (IOcrPostProcessor processor in options.PostProcessors)
                        result = processor.Process(result);
                }

                return result;
            }
            finally
            {
                NativeMethods.TessDeleteText(textPtr);
            }
        }

        private void ApplyEngineVariables()
        {
            if (_options.AutoColumns)
                SetRequiredVariable("textord_auto_columns", "1");

            if (_options.EstimateFontAttributes)
                SetRequiredVariable("lstm_font_attributes", "1");

            TrySetUserLexicon("user_words_file", _options.UserWordsPath);
            TrySetUserLexicon("user_patterns_file", _options.UserPatternsPath);

            if (_options.Variables is null)
                return;

            foreach ((string name, string value) in _options.Variables)
            {
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                SetRequiredVariable(name, value ?? string.Empty);
            }
        }

        private void TrySetUserLexicon(string variableName, string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            if (!File.Exists(path))
                throw new OcrException($"User lexicon file not found: {path}");

            // Best-effort: variable names differ across Tesseract builds.
            if (!NativeMethods.TessBaseApiSetVariable(_apiHandle, variableName, path))
                NativeMethods.TessBaseApiSetVariable(_apiHandle, variableName.Replace("_file", "_suffix", StringComparison.Ordinal), Path.GetFileName(path));
        }

        private void SetRequiredVariable(string name, string value)
        {
            if (!NativeMethods.TessBaseApiSetVariable(_apiHandle, name, value))
                throw new OcrException(
                    $"Failed to set Tesseract variable '{name}'. Native runtime may be older than 5.5.5 or the name is unknown.");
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
        private string ReadTsv() => ReadExportText(NativeMethods.TessBaseApiGetTsvText);
        private string ReadBoxText() => ReadExportText(NativeMethods.TessBaseApiGetBoxText);
        private string ReadLstmBoxText() => ReadExportText(NativeMethods.TessBaseApiGetLstmBoxText);

        private string ReadExportText(Func<IntPtr, int, IntPtr> getter)
        {
            IntPtr ptr;
            try
            {
                ptr = getter(_apiHandle, 0);
            }
            catch (EntryPointNotFoundException)
            {
                // Optional export not present in the packaged native binary.
                return string.Empty;
            }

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

        /// <summary>
        /// Collects requested layout levels in a single ResultIterator pass when words are needed;
        /// otherwise uses one pass per requested higher level.
        /// </summary>
        private void CollectLayout(
            OcrOptions options,
            bool needWords,
            bool needLines,
            bool needParagraphs,
            bool needBlocks,
            out List<OcrWord>? words,
            out List<OcrLine>? lines,
            out List<OcrParagraph>? paragraphs,
            out List<OcrBlock>? blocks)
        {
            words = null;
            lines = null;
            paragraphs = null;
            blocks = null;

            if (!needWords && !needLines && !needParagraphs && !needBlocks)
                return;

            // Prefer a single word-level walk that also snapshots line/para/block starts.
            if (needWords)
            {
                CollectWordsAndAncestors(options, needLines, needParagraphs, needBlocks, out words, out lines, out paragraphs, out blocks);
                return;
            }

            if (needLines)
                lines = CollectLevelLines();
            if (needParagraphs)
                paragraphs = CollectLevelParagraphs();
            if (needBlocks)
                blocks = CollectLevelBlocks();
        }

        private void CollectWordsAndAncestors(
            OcrOptions options,
            bool needLines,
            bool needParagraphs,
            bool needBlocks,
            out List<OcrWord>? words,
            out List<OcrLine>? lines,
            out List<OcrParagraph>? paragraphs,
            out List<OcrBlock>? blocks)
        {
            words = OcrListPool.RentWords(128);
            lines = needLines ? OcrListPool.RentLines(32) : null;
            paragraphs = needParagraphs ? OcrListPool.RentParagraphs(16) : null;
            blocks = needBlocks ? OcrListPool.RentBlocks(8) : null;

            IntPtr iterator = NativeMethods.TessBaseApiGetIterator(_apiHandle);
            if (iterator == IntPtr.Zero)
                return;

            int wordLevel = (int)PageIteratorLevel.Word;
            int lineLevel = (int)PageIteratorLevel.TextLine;
            int paraLevel = (int)PageIteratorLevel.Paragraph;
            int blockLevel = (int)PageIteratorLevel.Block;
            bool estimateFont = options.EstimateFontAttributes;

            bool needAncestors = needBlocks || needParagraphs || needLines;
            IntPtr pageIterator = IntPtr.Zero;
            string wordText = string.Empty;
            float confidence = 0f;
            int left = 0, top = 0, right = 0, bottom = 0;
            OcrFontAttributes? fontAttributes = null;

            try
            {
                do
                {
                    // Resolve page iterator once per word; skip ancestor probes when unused.
                    pageIterator = NativeMethods.TessResultIteratorGetPageIterator(iterator);

                    if (needAncestors && pageIterator != IntPtr.Zero)
                    {
                        if (needBlocks && NativeMethods.TessPageIteratorIsAtBeginningOf(pageIterator, blockLevel))
                            TryAddBlock(iterator, pageIterator, blockLevel, blocks!);

                        if (needParagraphs && NativeMethods.TessPageIteratorIsAtBeginningOf(pageIterator, paraLevel))
                            TryAddParagraph(iterator, pageIterator, paraLevel, paragraphs!);

                        if (needLines && NativeMethods.TessPageIteratorIsAtBeginningOf(pageIterator, lineLevel))
                            TryAddLine(iterator, pageIterator, lineLevel, lines!);
                    }

                    // Text first: empty words skip confidence/bbox/font P/Invokes entirely.
                    if (!TryReadIteratorText(iterator, wordLevel, out wordText))
                        continue;

                    confidence = NativeMethods.TessResultIteratorConfidence(iterator, wordLevel);
                    GetBoundingBox(pageIterator, wordLevel, out left, out top, out right, out bottom);

                    fontAttributes = null;
                    if (estimateFont)
                        fontAttributes = ReadFontAttributes(iterator);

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
            catch (EntryPointNotFoundException)
            {
                // Older native builds without IsAtBeginningOf — fall back to separate passes.
                if (iterator != IntPtr.Zero)
                {
                    NativeMethods.TessResultIteratorDelete(iterator);
                    iterator = IntPtr.Zero;
                }

                words = CollectWordsFallback(options);
                lines = needLines ? CollectLevelLines() : null;
                paragraphs = needParagraphs ? CollectLevelParagraphs() : null;
                blocks = needBlocks ? CollectLevelBlocks() : null;
                return;
            }
            finally
            {
                if (iterator != IntPtr.Zero)
                    NativeMethods.TessResultIteratorDelete(iterator);
            }
        }

        private List<OcrWord> CollectWordsFallback(OcrOptions options)
        {
            var words = OcrListPool.RentWords(128);
            IntPtr iterator = NativeMethods.TessBaseApiGetIterator(_apiHandle);
            if (iterator == IntPtr.Zero)
                return words;

            int wordLevel = (int)PageIteratorLevel.Word;
            bool estimateFont = options.EstimateFontAttributes;
            string wordText = string.Empty;
            float confidence = 0f;
            IntPtr pageIterator = IntPtr.Zero;
            int left = 0, top = 0, right = 0, bottom = 0;
            OcrFontAttributes? fontAttributes = null;
            try
            {
                do
                {
                    if (!TryReadIteratorText(iterator, wordLevel, out wordText))
                        continue;

                    confidence = NativeMethods.TessResultIteratorConfidence(iterator, wordLevel);
                    pageIterator = NativeMethods.TessResultIteratorGetPageIterator(iterator);
                    GetBoundingBox(pageIterator, wordLevel, out left, out top, out right, out bottom);

                    fontAttributes = estimateFont ? ReadFontAttributes(iterator) : null;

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

        private List<OcrLine> CollectLevelLines()
        {
            var list = OcrListPool.RentLines(32);
            CollectLevel(PageIteratorLevel.TextLine, (text, conf, l, t, r, b) =>
                list.Add(new OcrLine { Text = text, Confidence = conf, Left = l, Top = t, Right = r, Bottom = b }));
            return list;
        }

        private List<OcrParagraph> CollectLevelParagraphs()
        {
            var list = OcrListPool.RentParagraphs(16);
            CollectLevel(PageIteratorLevel.Paragraph, (text, conf, l, t, r, b) =>
                list.Add(new OcrParagraph { Text = text, Confidence = conf, Left = l, Top = t, Right = r, Bottom = b }));
            return list;
        }

        private List<OcrBlock> CollectLevelBlocks()
        {
            var list = OcrListPool.RentBlocks(8);
            CollectLevel(PageIteratorLevel.Block, (text, conf, l, t, r, b) =>
                list.Add(new OcrBlock { Text = text, Confidence = conf, Left = l, Top = t, Right = r, Bottom = b }));
            return list;
        }

        private void CollectLevel(PageIteratorLevel level, Action<string, float, int, int, int, int> add)
        {
            IntPtr iterator = NativeMethods.TessBaseApiGetIterator(_apiHandle);
            if (iterator == IntPtr.Zero)
                return;

            int levelValue = (int)level;
            string text = string.Empty;
            float confidence = 0f;
            IntPtr pageIterator = IntPtr.Zero;
            int left = 0, top = 0, right = 0, bottom = 0;
            try
            {
                do
                {
                    if (!TryReadIteratorText(iterator, levelValue, out text))
                        continue;

                    confidence = NativeMethods.TessResultIteratorConfidence(iterator, levelValue);
                    pageIterator = NativeMethods.TessResultIteratorGetPageIterator(iterator);
                    GetBoundingBox(pageIterator, levelValue, out left, out top, out right, out bottom);
                    add(text, confidence, left, top, right, bottom);
                }
                while (NativeMethods.TessResultIteratorNext(iterator, levelValue));
            }
            finally
            {
                NativeMethods.TessResultIteratorDelete(iterator);
            }
        }

        private static void TryAddLine(IntPtr iterator, IntPtr pageIterator, int level, List<OcrLine> lines)
        {
            if (!TryReadIteratorText(iterator, level, out string text))
                return;
            GetBoundingBox(pageIterator, level, out int left, out int top, out int right, out int bottom);
            lines.Add(new OcrLine
            {
                Text = text,
                Confidence = NativeMethods.TessResultIteratorConfidence(iterator, level),
                Left = left,
                Top = top,
                Right = right,
                Bottom = bottom
            });
        }

        private static void TryAddParagraph(IntPtr iterator, IntPtr pageIterator, int level, List<OcrParagraph> paragraphs)
        {
            if (!TryReadIteratorText(iterator, level, out string text))
                return;
            GetBoundingBox(pageIterator, level, out int left, out int top, out int right, out int bottom);
            paragraphs.Add(new OcrParagraph
            {
                Text = text,
                Confidence = NativeMethods.TessResultIteratorConfidence(iterator, level),
                Left = left,
                Top = top,
                Right = right,
                Bottom = bottom
            });
        }

        private static void TryAddBlock(IntPtr iterator, IntPtr pageIterator, int level, List<OcrBlock> blocks)
        {
            if (!TryReadIteratorText(iterator, level, out string text))
                return;
            GetBoundingBox(pageIterator, level, out int left, out int top, out int right, out int bottom);
            blocks.Add(new OcrBlock
            {
                Text = text,
                Confidence = NativeMethods.TessResultIteratorConfidence(iterator, level),
                Left = left,
                Top = top,
                Right = right,
                Bottom = bottom
            });
        }

        private static string ReadIteratorText(IntPtr iterator, int level)
            => TryReadIteratorText(iterator, level, out string text) ? text : string.Empty;

        private static bool TryReadIteratorText(IntPtr iterator, int level, out string text)
        {
            text = string.Empty;
            IntPtr textPtr = NativeMethods.TessResultIteratorGetUtf8Text(iterator, level);
            if (textPtr == IntPtr.Zero)
                return false;

            try
            {
                unsafe
                {
                    // Skip UTF-8 marshal + Trim when the native buffer is empty.
                    if (*(byte*)textPtr == 0)
                        return false;
                }

                text = OcrTextMath.TrimAscii(NativeMethods.PtrToUtf8String(textPtr));
                return text.Length > 0;
            }
            finally
            {
                NativeMethods.TessDeleteText(textPtr);
            }
        }

        private static OcrFontAttributes ReadFontAttributes(IntPtr iterator)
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

            return new OcrFontAttributes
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

        private static void GetBoundingBox(IntPtr pageIterator, int level, out int left, out int top, out int right, out int bottom)
        {
            left = top = right = bottom = 0;
            if (pageIterator == IntPtr.Zero)
                return;

            NativeMethods.TessPageIteratorBoundingBox(pageIterator, level, out left, out top, out right, out bottom);
        }

        // Kept for ReadTable which still needs a word list.
        private IReadOnlyList<OcrWord> CollectWords(OcrOptions options)
        {
            CollectWordsAndAncestors(options, needLines: false, needParagraphs: false, needBlocks: false,
                out List<OcrWord>? words, out _, out _, out _);
            return words ?? (IReadOnlyList<OcrWord>)Array.Empty<OcrWord>();
        }

        private string? GetDataPath()
        {
            IntPtr ptr = NativeMethods.TessBaseApiGetDatapath(_apiHandle);
            if (ptr == IntPtr.Zero)
                return null;
            return NativeMethods.PtrToUtf8String(ptr);
        }

        private IntPtr LoadPixFromPath(string imagePath, OcrOptions? sessionOptions = null)
            => OcrImageLoader.LoadPixFromPath(imagePath, (sessionOptions ?? _options).InputPolicy);

        private IntPtr LoadPixFromStream(Stream imageStream, OcrOptions? sessionOptions = null)
            => OcrImageLoader.LoadPixFromStream(imageStream, (sessionOptions ?? _options).InputPolicy);

        private static string? MapScriptToLanguage(string? script)
        {
            if (string.IsNullOrWhiteSpace(script))
                return null;

            return script.ToLowerInvariant() switch
            {
                "latin" => "eng",
                "french" => "fra",
                "fraktur" => "deu",
                "cyrillic" => "rus",
                "greek" => "ell",
                "arabic" => "ara",
                "han" or "japanese" or "korean" => null,
                _ => null
            };
        }

        private static string StripExtension(string path, string extension)
        {
            if (path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return path[..^extension.Length];
            return path;
        }

        private static int GetStreamSnapshotHint(Stream input)
        {
            if (input.CanSeek)
            {
                long remaining = input.Length - input.Position;
                if (remaining > 0 && remaining <= int.MaxValue)
                    return (int)remaining;
            }

            return 64 * 1024;
        }

        private static int CopyStream(Stream input, ref byte[] buffer)
        {
            if (input is MemoryStream memoryStream && memoryStream.TryGetBuffer(out ArraySegment<byte> segment) && segment.Array is not null)
            {
                if (buffer.Length < segment.Count)
                {
                    System.Buffers.ArrayPool<byte>.Shared.Return(buffer);
                    buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(segment.Count);
                }

                Buffer.BlockCopy(segment.Array, segment.Offset, buffer, 0, segment.Count);
                return segment.Count;
            }

            int offset = 0;
            while (true)
            {
                if (offset == buffer.Length)
                {
                    byte[] bigger = System.Buffers.ArrayPool<byte>.Shared.Rent(buffer.Length * 2);
                    Buffer.BlockCopy(buffer, 0, bigger, 0, offset);
                    System.Buffers.ArrayPool<byte>.Shared.Return(buffer);
                    buffer = bigger;
                }

                int read = input.Read(buffer, offset, buffer.Length - offset);
                if (read == 0)
                    return offset;
                offset += read;
            }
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
