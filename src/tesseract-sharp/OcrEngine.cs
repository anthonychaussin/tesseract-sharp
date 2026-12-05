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
        /// Clears recognition results and the adaptive classifier so the engine can be reused.
        /// </summary>
        public void ResetForReuse()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            NativeMethods.TessBaseApiClear(_apiHandle);
            NativeMethods.TessBaseApiClearAdaptiveClassifier(_apiHandle);
        }

        /// <inheritdoc />
        public OcrResult Read(string imagePath)
            => Read(imagePath, progress: null, cancellationToken: default);

        /// <summary>
        /// Reads an image file with optional progress and cancellation.
        /// </summary>
        public OcrResult Read(string imagePath, IProgress<OcrProgress>? progress, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            IntPtr pix = LoadPixFromPath(imagePath);
            return ReadInternal(pix, _options.Region, progress, cancellationToken, page: 0, destroyPix: true);
        }

        /// <inheritdoc />
        public OcrResult Read(Stream imageStream)
            => Read(imageStream, progress: null, cancellationToken: default);

        /// <summary>
        /// Reads an image stream with optional progress and cancellation.
        /// </summary>
        public OcrResult Read(Stream imageStream, IProgress<OcrProgress>? progress, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(imageStream);
            IntPtr pix = LoadPixFromStream(imageStream);
            return ReadInternal(pix, _options.Region, progress, cancellationToken, page: 0, destroyPix: true);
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
        /// Reads all pages from a multipage TIFF (or a single-page image).
        /// </summary>
        public IReadOnlyList<OcrPageResult> ReadDocument(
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

            // Prefer multipage TIFF when Leptonica exports are available; otherwise single image.
            if (TryReadMultipageTiff(path, progress, cancellationToken, out IReadOnlyList<OcrPageResult>? multipage)
                && multipage is not null)
            {
                return multipage;
            }

            if (TryReadTiffPages(path, progress, cancellationToken, out IReadOnlyList<OcrPageResult>? tiffPages)
                && tiffPages is not null
                && tiffPages.Count > 0)
            {
                return tiffPages;
            }

            // Single-page / non-TIFF image (including image-only formats Leptonica opens).
            // Image-only PDFs are not rendered by Leptonica — convert to TIFF/PNG or use Batch.
            OcrResult single = Read(path, progress, cancellationToken);
            return [new OcrPageResult { PageIndex = 0, Result = single }];
        }

        private bool TryReadMultipageTiff(
            string path,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken,
            out IReadOnlyList<OcrPageResult>? pages)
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

            try
            {
                int count = NativeMethods.PixaGetCount(pixa);
                if (count <= 0)
                    return false;

                var results = new List<OcrPageResult>(count);
                for (int i = 0; i < count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    IntPtr pix = NativeMethods.PixaGetPix(pixa, i, NativeMethods.L_CLONE);
                    if (pix == IntPtr.Zero)
                        throw new OcrException($"Failed to read TIFF page {i}.");

                    OcrResult result = ReadInternal(pix, _options.Region, progress, cancellationToken, page: i, destroyPix: true);
                    results.Add(new OcrPageResult { PageIndex = i, Result = result });
                }

                pages = results;
                return true;
            }
            finally
            {
                IntPtr pixaRef = pixa;
                NativeMethods.PixaDestroy(ref pixaRef);
            }
        }

        private bool TryReadTiffPages(
            string path,
            IProgress<OcrProgress>? progress,
            CancellationToken cancellationToken,
            out IReadOnlyList<OcrPageResult>? pages)
        {
            pages = null;
            var results = new List<OcrPageResult>();
            try
            {
                for (int i = 0; i < 512; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    IntPtr pix = NativeMethods.PixReadTiff(path, i);
                    if (pix == IntPtr.Zero)
                        break;

                    OcrResult result = ReadInternal(pix, _options.Region, progress, cancellationToken, page: i, destroyPix: true);
                    results.Add(new OcrPageResult { PageIndex = i, Result = result });
                }
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }

            if (results.Count == 0)
                return false;

            pages = results;
            return true;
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
            byte[] buffer = ReadAllBytes(imageStream);
            return Task.Run(() =>
            {
                using var ms = new MemoryStream(buffer, writable: false);
                return Read(ms, progress, cancellationToken);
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
            OcrResult result = Read(imagePath, _options.With(includeAlto: true), null, default);
            File.WriteAllText(outputPath, result.Alto ?? string.Empty);
        }

        /// <summary>
        /// Writes PAGE XML for the given image to a file.
        /// </summary>
        public void WritePageXml(string imagePath, string outputPath)
        {
            OcrResult result = Read(imagePath, _options.With(includePageXml: true), null, default);
            File.WriteAllText(outputPath, result.PageXml ?? string.Empty);
        }

        /// <summary>
        /// Writes TSV for the given image to a file.
        /// </summary>
        public void WriteTsv(string imagePath, string outputPath)
        {
            OcrResult result = Read(imagePath, _options.With(includeTsv: true), null, default);
            File.WriteAllText(outputPath, result.Tsv ?? string.Empty);
        }

        /// <summary>
        /// Writes BOX text for the given image to a file.
        /// </summary>
        public void WriteBox(string imagePath, string outputPath)
        {
            OcrResult result = Read(imagePath, _options.With(includeBoxText: true), null, default);
            File.WriteAllText(outputPath, result.BoxText ?? string.Empty);
        }

        private OcrResult Read(string imagePath, OcrOptions optionsOverride, IProgress<OcrProgress>? progress, CancellationToken cancellationToken)
        {
            // Temporary override of include flags without re-init when only export flags differ.
            IntPtr pix = LoadPixFromPath(imagePath);
            OcrOptions previous = _options;
            // We cannot swap readonly _options; use ReadInternal with flag overrides via local options parameter.
            return ReadInternal(pix, optionsOverride.Region ?? _options.Region, progress, cancellationToken, 0, true, optionsOverride);
        }

        private void InitLanguage(string language)
        {
            string lang = string.IsNullOrWhiteSpace(language) ? "eng" : language;
            string tessdataPath = TessdataLocator.ResolveTessdataPath(_options.TessdataPath, lang, _options.AllowDownload);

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
                bool collectWords = options.IncludeWords
                    || options.EstimateFontAttributes
                    || options.MinWordConfidence is not null
                    || options.DropLowConfidenceWords;

                IReadOnlyList<OcrWord>? words = collectWords ? CollectWords(options) : null;
                IReadOnlyList<OcrWord>? lowConfidence = null;
                bool isReliable = true;

                if (options.MinMeanConfidence is float minMean && confidence < minMean)
                    isReliable = false;

                if (words is not null && options.MinWordConfidence is float minWord)
                {
                    lowConfidence = words.Where(w => w.Confidence < minWord).ToList();
                    if (lowConfidence.Count > 0)
                        isReliable = false;

                    if (options.DropLowConfidenceWords)
                    {
                        words = words.Where(w => w.Confidence >= minWord).ToList();
                        text = string.Join(' ', words.Select(w => w.Text));
                    }
                }

                if (options.ApplyTextCorrection)
                    text = OcrTextCorrector.Correct(text);

                OcrResult result = new()
                {
                    Text = text,
                    Confidence = confidence,
                    IsReliable = isReliable,
                    LowConfidenceWords = lowConfidence,
                    Words = options.IncludeWords || options.EstimateFontAttributes ? words : (collectWords ? words : null),
                    Lines = options.IncludeLines ? CollectLines() : null,
                    Paragraphs = options.IncludeParagraphs ? CollectParagraphs() : null,
                    Blocks = options.IncludeBlocks ? CollectBlocks() : null,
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

        private IReadOnlyList<OcrWord> CollectWords(OcrOptions options)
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
                    if (options.EstimateFontAttributes)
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

        private IntPtr LoadPixFromPath(string imagePath)
            => OcrImageLoader.LoadPixFromPath(imagePath, _options.InputPolicy);

        private IntPtr LoadPixFromStream(Stream imageStream)
            => OcrImageLoader.LoadPixFromStream(imageStream, _options.InputPolicy);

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
