using System.Text.RegularExpressions;
using tesseract_sharp.Interop;
using tesseract_sharp.Loader;

namespace tesseract_sharp
{
    /// <summary>
    /// Convenience static OCR helpers.
    /// </summary>
    /// <remarks>
    /// Calls reuse warm engines from <see cref="OcrSharedEngineCache"/> (reset between pages, no re-init).
    /// Layout collections are off by default; preprocess defaults to adaptive <see cref="OcrPreprocessOptions.Auto"/> (set null to disable).
    /// </remarks>
    public static class Ocr
    {
        /// <summary>
        /// Reads text from the specified image and returns only the text.
        /// </summary>
        public static string ReadText(string imagePath, OcrOptions? options = null)
            => Read(imagePath, options).Text;

        /// <summary>
        /// Reads text from the specified image stream and returns only the text.
        /// </summary>
        public static string ReadText(Stream imageStream, OcrOptions? options = null)
            => Read(imageStream, options).Text;

        /// <summary>
        /// Reads text from the specified image and returns a detailed result.
        /// </summary>
        public static OcrResult Read(string imagePath, OcrOptions? options = null)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            if (resolved.ConsensusMode == OcrConsensusMode.Dual)
                return ReadWithConsensus(imagePath, resolved);

            return WithWarmEngine(resolved, engine => engine.Read(imagePath, resolved));
        }

        /// <summary>
        /// Reads text from the specified image stream and returns a detailed result.
        /// </summary>
        public static OcrResult Read(Stream imageStream, OcrOptions? options = null)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            if (resolved.ConsensusMode == OcrConsensusMode.Dual)
            {
                if (!imageStream.CanSeek)
                    throw new OcrException("Dual consensus requires a seekable image stream.");
                long pos = imageStream.Position;
                OcrResult primary = ReadSinglePass(imageStream, CloneForMode(resolved, EngineMode.LstmOnly));
                imageStream.Position = pos;
                OcrResult secondary = ReadSinglePass(imageStream, CloneForMode(resolved, EngineMode.TesseractOnly));
                return OcrConsensus.Merge(primary, secondary);
            }

            return WithWarmEngine(resolved, engine => engine.Read(imageStream, resolved));
        }

        /// <summary>
        /// OCRs many image files sequentially on one warm engine (fastest for ordered workloads).
        /// </summary>
        public static IReadOnlyList<OcrResult> ReadMany(
            IEnumerable<string> imagePaths,
            OcrOptions? options = null,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            return WithWarmEngine(resolved, engine => engine.ReadMany(imagePaths, resolved, progress, cancellationToken));
        }

        /// <summary>
        /// Reads all pages from a multipage TIFF or a single-page image on a warm engine.
        /// </summary>
        /// <remarks>
        /// Prefer multipage TIFF. Image-only PDFs are not rendered by Leptonica; convert to TIFF/PNG
        /// or pass individual page files to <see cref="Batch"/> / <see cref="ReadMany"/>.
        /// </remarks>
        public static IReadOnlyList<OcrPageResult> ReadDocument(
            string path,
            OcrOptions? options = null,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            return WithWarmEngine(resolved, engine => engine.ReadDocument(path, progress, cancellationToken));
        }

        /// <summary>
        /// Asynchronously reads a multipage document.
        /// </summary>
        public static Task<IReadOnlyList<OcrPageResult>> ReadDocumentAsync(
            string path,
            OcrOptions? options = null,
            IProgress<OcrProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OcrOptions resolved = options ?? new OcrOptions();
            return Task.Run(
                () => WithWarmEngine(resolved, engine => engine.ReadDocument(path, progress, cancellationToken)),
                cancellationToken);
        }

        /// <summary>
        /// Detects script / orientation / language hints via OSD.
        /// </summary>
        public static OcrLanguageDetection DetectLanguage(string imagePath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(language: options?.Language ?? "eng");
            return WithWarmEngine(resolved, engine => engine.DetectLanguage(imagePath));
        }

        /// <summary>
        /// Detects script / orientation / language hints via OSD.
        /// </summary>
        public static OcrLanguageDetection DetectLanguage(Stream imageStream, OcrOptions? options = null)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            return WithWarmEngine(resolved, engine => engine.DetectLanguage(imageStream));
        }

        /// <summary>
        /// Reads text from a region of interest in an image file.
        /// </summary>
        public static OcrResult ReadRegion(string imagePath, OcrRect region, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(region: region);
            return WithWarmEngine(resolved, engine => engine.ReadRegion(imagePath, region));
        }

        /// <summary>
        /// Reads text from a region of interest in an image stream.
        /// </summary>
        public static OcrResult ReadRegion(Stream imageStream, OcrRect region, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(region: region);
            return WithWarmEngine(resolved, engine => engine.ReadRegion(imageStream, region));
        }

        /// <summary>
        /// Reads text lines from an image file.
        /// </summary>
        public static IReadOnlyList<OcrLine> ReadLines(string imagePath, OcrOptions? options = null)
        {
            OcrResult result = Read(imagePath, (options ?? new OcrOptions()).With(includeLines: true));
            return result.Lines ?? Array.Empty<OcrLine>();
        }

        /// <summary>
        /// Reads text lines from an image stream.
        /// </summary>
        public static IReadOnlyList<OcrLine> ReadLines(Stream imageStream, OcrOptions? options = null)
        {
            OcrResult result = Read(imageStream, (options ?? new OcrOptions()).With(includeLines: true));
            return result.Lines ?? Array.Empty<OcrLine>();
        }

        /// <summary>
        /// Reads text blocks from an image file.
        /// </summary>
        public static IReadOnlyList<OcrBlock> ReadBlocks(string imagePath, OcrOptions? options = null)
        {
            OcrResult result = Read(imagePath, (options ?? new OcrOptions()).With(includeBlocks: true));
            return result.Blocks ?? Array.Empty<OcrBlock>();
        }

        /// <summary>
        /// Reads text blocks from an image stream.
        /// </summary>
        public static IReadOnlyList<OcrBlock> ReadBlocks(Stream imageStream, OcrOptions? options = null)
        {
            OcrResult result = Read(imageStream, (options ?? new OcrOptions()).With(includeBlocks: true));
            return result.Blocks ?? Array.Empty<OcrBlock>();
        }

        /// <summary>
        /// Reconstructs a table heuristically from word bounding boxes.
        /// </summary>
        public static OcrTable ReadTable(string imagePath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeWords: true);
            return WithWarmEngine(resolved, engine => engine.ReadTable(imagePath));
        }

        /// <summary>
        /// Reconstructs a table heuristically from word bounding boxes.
        /// </summary>
        public static OcrTable ReadTable(Stream imageStream, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeWords: true);
            return WithWarmEngine(resolved, engine => engine.ReadTable(imageStream));
        }

        /// <summary>
        /// Asynchronously reads a detailed OCR result from an image file.
        /// </summary>
        public static Task<OcrResult> ReadAsync(
            string imagePath,
            OcrOptions? options = null,
            CancellationToken cancellationToken = default,
            IProgress<OcrProgress>? progress = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OcrOptions resolved = options ?? new OcrOptions();
            return Task.Run(
                () => WithWarmEngine(resolved, engine => engine.Read(imagePath, resolved, progress, cancellationToken)),
                cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a detailed OCR result from an image stream.
        /// </summary>
        public static Task<OcrResult> ReadAsync(
            Stream imageStream,
            OcrOptions? options = null,
            CancellationToken cancellationToken = default,
            IProgress<OcrProgress>? progress = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(imageStream);
            OcrOptions resolved = options ?? new OcrOptions();

            byte[] rented = System.Buffers.ArrayPool<byte>.Shared.Rent(
                imageStream.CanSeek && imageStream.Length - imageStream.Position is long rem and > 0 and <= int.MaxValue
                    ? (int)rem
                    : 64 * 1024);
            int length;
            try
            {
                length = CopyStreamToBuffer(imageStream, ref rented);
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
                    using var copy = new MemoryStream(rented, 0, length, writable: false, publiclyVisible: true);
                    return WithWarmEngine(resolved, engine => engine.Read(copy, resolved, progress, cancellationToken));
                }
                finally
                {
                    System.Buffers.ArrayPool<byte>.Shared.Return(rented);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads plain text from an image file.
        /// </summary>
        public static async Task<string> ReadTextAsync(string imagePath, OcrOptions? options = null, CancellationToken cancellationToken = default)
            => (await ReadAsync(imagePath, options, cancellationToken).ConfigureAwait(false)).Text;

        /// <summary>
        /// Asynchronously reads plain text from an image stream.
        /// </summary>
        public static async Task<string> ReadTextAsync(Stream imageStream, OcrOptions? options = null, CancellationToken cancellationToken = default)
            => (await ReadAsync(imageStream, options, cancellationToken).ConfigureAwait(false)).Text;

        /// <summary>
        /// Runs OCR on multiple images in parallel using an <see cref="OcrEnginePool"/>.
        /// </summary>
        /// <remarks>
        /// Each rented engine is used by a single worker thread.
        /// </remarks>
        public static async Task<IReadOnlyList<OcrBatchItem>> Batch(
            IEnumerable<string> imagePaths,
            OcrOptions? options = null,
            int maxDegreeOfParallelism = -1,
            CancellationToken cancellationToken = default,
            IProgress<OcrProgress>? progress = null)
        {
            ArgumentNullException.ThrowIfNull(imagePaths);

            string[] paths = imagePaths as string[] ?? [.. imagePaths];
            var results = new OcrBatchItem[paths.Length];
            OcrOptions resolved = options ?? new OcrOptions();

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism,
                CancellationToken = cancellationToken
            };

            await Parallel.ForEachAsync(
                Enumerable.Range(0, paths.Length),
                parallelOptions,
                async (index, ct) =>
                {
                    string path = paths[index];
                    try
                    {
                        ct.ThrowIfCancellationRequested();
                        OcrResult result = await Task.Run(() =>
                        {
                            using OcrEngineLease lease = OcrSharedEngineCache.Rent(resolved);
                            return lease.Engine.Read(path, resolved, progress, ct);
                        }, ct).ConfigureAwait(false);

                        results[index] = new OcrBatchItem { Path = path, Result = result };
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        results[index] = new OcrBatchItem { Path = path, Exception = ex };
                    }
                }).ConfigureAwait(false);

            return results;
        }

        /// <summary>
        /// OCRs many images sequentially on one warm engine (lower memory / no parallel init).
        /// </summary>
        public static IReadOnlyList<OcrBatchItem> BatchSequential(
            IEnumerable<string> imagePaths,
            OcrOptions? options = null,
            CancellationToken cancellationToken = default,
            IProgress<OcrProgress>? progress = null)
        {
            ArgumentNullException.ThrowIfNull(imagePaths);
            string[] paths = imagePaths as string[] ?? [.. imagePaths];
            OcrOptions resolved = options ?? new OcrOptions();
            var results = new OcrBatchItem[paths.Length];

            using OcrEngineLease lease = OcrSharedEngineCache.Rent(resolved);
            for (int i = 0; i < paths.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string path = paths[i];
                try
                {
                    progress?.Report(new OcrProgress
                    {
                        Page = i,
                        Percent = paths.Length == 0 ? 100 : (i * 100) / paths.Length
                    });
                    OcrResult result = lease.Engine.Read(path, resolved, progress: null, cancellationToken);
                    results[i] = new OcrBatchItem { Path = path, Result = result };
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    results[i] = new OcrBatchItem { Path = path, Exception = ex };
                }
            }

            return results;
        }

        /// <summary>
        /// Returns whether the image text contains <paramref name="needle"/>.
        /// </summary>
        public static bool Contains(string imagePath, string needle, StringComparison comparison = StringComparison.OrdinalIgnoreCase, OcrOptions? options = null)
            => OcrTextSearch.Contains(ReadText(imagePath, options), needle, comparison);

        /// <summary>
        /// Returns whether the stream text contains <paramref name="needle"/>.
        /// </summary>
        public static bool Contains(Stream imageStream, string needle, StringComparison comparison = StringComparison.OrdinalIgnoreCase, OcrOptions? options = null)
            => OcrTextSearch.Contains(ReadText(imageStream, options), needle, comparison);

        /// <summary>
        /// Returns whether already-recognized text contains <paramref name="needle"/>.
        /// </summary>
        public static bool ContainsText(string text, string needle, StringComparison comparison = StringComparison.OrdinalIgnoreCase)
            => OcrTextSearch.Contains(text, needle, comparison);

        /// <summary>
        /// Finds occurrences of <paramref name="needle"/> in an image. Bounding boxes require word layout.
        /// </summary>
        public static IReadOnlyList<OcrMatch> FindText(
            string imagePath,
            string needle,
            StringComparison comparison = StringComparison.OrdinalIgnoreCase,
            bool includeBoundingBoxes = false,
            OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeWords: includeBoundingBoxes || (options?.IncludeWords ?? false));
            OcrResult result = Read(imagePath, resolved);
            return OcrTextSearch.FindText(result.Text, needle, comparison, includeBoundingBoxes ? result.Words : null);
        }

        /// <summary>
        /// Finds occurrences of <paramref name="needle"/> in already-recognized text.
        /// </summary>
        public static IReadOnlyList<OcrMatch> FindTextInText(
            string text,
            string needle,
            StringComparison comparison = StringComparison.OrdinalIgnoreCase,
            IReadOnlyList<OcrWord>? words = null)
            => OcrTextSearch.FindText(text, needle, comparison, words);

        /// <summary>
        /// Finds regex matches in an image.
        /// </summary>
        public static IReadOnlyList<OcrMatch> FindMatches(
            string imagePath,
            Regex pattern,
            bool includeBoundingBoxes = false,
            OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeWords: includeBoundingBoxes || (options?.IncludeWords ?? false));
            OcrResult result = Read(imagePath, resolved);
            return OcrTextSearch.FindMatches(result.Text, pattern, includeBoundingBoxes ? result.Words : null);
        }

        /// <summary>
        /// Finds regex matches in already-recognized text.
        /// </summary>
        public static IReadOnlyList<OcrMatch> FindMatchesInText(string text, Regex pattern, IReadOnlyList<OcrWord>? words = null)
            => OcrTextSearch.FindMatches(text, pattern, words);

        /// <summary>
        /// Writes a searchable PDF from an image.
        /// </summary>
        public static void WriteSearchablePdf(string imagePath, string pdfPath, OcrOptions? options = null)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            WithWarmEngine(resolved, engine =>
            {
                engine.WriteSearchablePdf(imagePath, pdfPath);
                return 0;
            });
        }

        /// <summary>
        /// Writes ALTO XML for an image to a file.
        /// </summary>
        public static void WriteAlto(string imagePath, string outputPath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeAlto: true);
            WithWarmEngine(resolved, engine =>
            {
                engine.WriteAlto(imagePath, outputPath);
                return 0;
            });
        }

        /// <summary>
        /// Writes PAGE XML for an image to a file.
        /// </summary>
        public static void WritePageXml(string imagePath, string outputPath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includePageXml: true);
            WithWarmEngine(resolved, engine =>
            {
                engine.WritePageXml(imagePath, outputPath);
                return 0;
            });
        }

        /// <summary>
        /// Writes TSV for an image to a file.
        /// </summary>
        public static void WriteTsv(string imagePath, string outputPath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeTsv: true);
            WithWarmEngine(resolved, engine =>
            {
                engine.WriteTsv(imagePath, outputPath);
                return 0;
            });
        }

        /// <summary>
        /// Writes BOX text for an image to a file.
        /// </summary>
        public static void WriteBox(string imagePath, string outputPath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeBoxText: true);
            WithWarmEngine(resolved, engine =>
            {
                engine.WriteBox(imagePath, outputPath);
                return 0;
            });
        }

        /// <summary>
        /// Renders an annotated PNG overlay with word boxes.
        /// </summary>
        public static void RenderOverlay(string imagePath, string outputPng, OcrOptions? options = null)
        {
            OcrResult result = Read(imagePath, (options ?? new OcrOptions()).With(includeWords: true));
            OcrOverlay.RenderOverlay(imagePath, outputPng, result);
        }

        /// <summary>
        /// Classifies a document image.
        /// </summary>
        public static OcrClassification ClassifyDocument(string imagePath, OcrOptions? options = null)
            => OcrClassifier.ClassifyText(ReadText(imagePath, options));

        /// <summary>
        /// Classifies already-recognized text.
        /// </summary>
        public static OcrClassification ClassifyDocumentText(string text)
            => OcrClassifier.ClassifyText(text);

        /// <summary>
        /// Compares OCR results of two images.
        /// </summary>
        public static OcrDiffResult Diff(string imageA, string imageB, OcrOptions? options = null, bool alignByLines = false)
            => OcrDiff.Compare(ReadText(imageA, options), ReadText(imageB, options), alignByLines);

        /// <summary>
        /// Compares an image OCR result to expected text.
        /// </summary>
        public static OcrDiffResult CompareToExpected(string imagePath, string expectedText, OcrOptions? options = null, bool alignByLines = false)
            => OcrDiff.Compare(ReadText(imagePath, options), expectedText, alignByLines);

        /// <summary>
        /// Extracts the first valid IBAN from an image.
        /// </summary>
        public static bool TryExtractIban(string imagePath, out string iban, OcrOptions? options = null)
            => OcrExtractors.TryFindIban(ReadTextCorrected(imagePath, options), out iban);

        /// <summary>
        /// Extracts IBANs from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractIbans(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindIbans(ReadTextCorrected(imagePath, options));

        /// <summary>
        /// Extracts IBANs from already-recognized text.
        /// </summary>
        public static IReadOnlyList<string> ExtractIbansFromText(string text)
            => OcrExtractors.FindIbans(text);

        /// <summary>
        /// Extracts the first valid SIRET from an image.
        /// </summary>
        public static bool TryExtractSiret(string imagePath, out string siret, OcrOptions? options = null)
            => OcrExtractors.TryFindSiret(ReadTextCorrected(imagePath, options), out siret);

        /// <summary>
        /// Extracts SIRETs from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractSirets(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindSirets(ReadTextCorrected(imagePath, options));

        /// <summary>
        /// Extracts SIRETs from already-recognized text.
        /// </summary>
        public static IReadOnlyList<string> ExtractSiretsFromText(string text)
            => OcrExtractors.FindSirets(text);

        /// <summary>
        /// Extracts dates from an image.
        /// </summary>
        public static IReadOnlyList<DateOnly> ExtractDates(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindDates(ReadText(imagePath, options));

        /// <summary>
        /// Extracts dates from already-recognized text.
        /// </summary>
        public static IReadOnlyList<DateOnly> ExtractDatesFromText(string text)
            => OcrExtractors.FindDates(text);

        /// <summary>
        /// Extracts monetary amounts from an image.
        /// </summary>
        public static IReadOnlyList<decimal> ExtractAmounts(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindAmounts(ReadText(imagePath, options));

        /// <summary>
        /// Extracts monetary amounts from already-recognized text.
        /// </summary>
        public static IReadOnlyList<decimal> ExtractAmountsFromText(string text)
            => OcrExtractors.FindAmounts(text);

        /// <summary>
        /// Extracts French VAT numbers from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractVatNumbers(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindVatNumbers(ReadTextCorrected(imagePath, options));

        /// <summary>
        /// Extracts French VAT numbers from text.
        /// </summary>
        public static IReadOnlyList<string> ExtractVatNumbersFromText(string text)
            => OcrExtractors.FindVatNumbers(text);

        /// <summary>
        /// Extracts BIC codes from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractBics(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindBics(ReadTextCorrected(imagePath, options));

        /// <summary>
        /// Extracts BIC codes from text.
        /// </summary>
        public static IReadOnlyList<string> ExtractBicsFromText(string text)
            => OcrExtractors.FindBics(text);

        /// <summary>
        /// Extracts invoice numbers from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractInvoiceNumbers(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindInvoiceNumbers(ReadText(imagePath, options));

        /// <summary>
        /// Extracts invoice numbers from text.
        /// </summary>
        public static IReadOnlyList<string> ExtractInvoiceNumbersFromText(string text)
            => OcrExtractors.FindInvoiceNumbers(text);

        /// <summary>
        /// Extracts French license plates from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractLicensePlates(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindLicensePlates(ReadTextCorrected(imagePath, options));

        /// <summary>
        /// Extracts French license plates from text.
        /// </summary>
        public static IReadOnlyList<string> ExtractLicensePlatesFromText(string text)
            => OcrExtractors.FindLicensePlates(text);

        /// <summary>
        /// Extracts postal addresses (CP + city) from an image.
        /// </summary>
        public static IReadOnlyList<(string PostalCode, string City)> ExtractPostalAddresses(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindPostalAddresses(ReadText(imagePath, options));

        /// <summary>
        /// Extracts postal addresses from text.
        /// </summary>
        public static IReadOnlyList<(string PostalCode, string City)> ExtractPostalAddressesFromText(string text)
            => OcrExtractors.FindPostalAddresses(text);

        /// <summary>
        /// Extracts EAN-like numeric codes from an image (OCR text patterns only).
        /// </summary>
        public static IReadOnlyList<string> ExtractEanCodes(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindEanCodes(ReadText(imagePath, options));

        /// <summary>
        /// Extracts EAN-like numeric codes from text.
        /// </summary>
        public static IReadOnlyList<string> ExtractEanCodesFromText(string text)
            => OcrExtractors.FindEanCodes(text);

        /// <summary>
        /// Extracts label/value form fields from an image via <see cref="OcrFormExtractor"/>.
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="options">Optional OCR options; lines and words are enabled automatically.</param>
        public static OcrFormResult ExtractFields(string imagePath, OcrOptions? options = null)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeLines: true, includeWords: true);
            return OcrFormExtractor.Extract(Read(imagePath, resolved));
        }

        /// <summary>
        /// Extracts label/value form fields from an existing recognition result.
        /// </summary>
        /// <param name="result">Previously computed OCR result.</param>
        public static OcrFormResult ExtractFields(OcrResult result)
            => OcrFormExtractor.Extract(result);

        /// <summary>
        /// Redacts common PII patterns (email, phone, IBAN, SIRET) from OCR text.
        /// </summary>
        /// <param name="text">Raw OCR text.</param>
        /// <returns>Masked text.</returns>
        public static string RedactPii(string text)
            => OcrPiiRedactor.RedactText(text);

        /// <summary>
        /// Runs OCR on an image then returns a result whose text has PII masked.
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="options">Optional OCR options.</param>
        public static OcrResult RedactPii(string imagePath, OcrOptions? options = null)
            => OcrPiiRedactor.RedactResult(Read(imagePath, options));

        /// <summary>
        /// Writes a PNG overlay with black boxes over word regions that look like PII.
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="outputPng">Destination PNG path.</param>
        /// <param name="options">Optional OCR options; words are enabled automatically.</param>
        public static void RenderRedactedOverlay(string imagePath, string outputPng, OcrOptions? options = null)
        {
            OcrResult result = Read(imagePath, (options ?? new OcrOptions()).With(includeWords: true));
            OcrOverlay.RenderRedactedOverlay(imagePath, outputPng, result);
        }

        /// <summary>
        /// Captures audit metadata (image SHA-256, options snapshot, native version).
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="options">OCR options to snapshot; defaults when omitted.</param>
        public static OcrAuditInfo CaptureAudit(string imagePath, OcrOptions? options = null)
            => OcrAudit.Capture(imagePath, options ?? new OcrOptions(), GetNativeVersion());

        /// <summary>
        /// Signs an OCR result payload with HMAC-SHA256.
        /// </summary>
        /// <param name="result">Result to serialize and sign.</param>
        /// <param name="key">Shared HMAC key.</param>
        /// <param name="audit">Optional audit metadata to attach.</param>
        public static OcrSignedResult SignResult(OcrResult result, string key, OcrAuditInfo? audit = null)
            => OcrResultSigning.Sign(result, key, audit);

        /// <summary>
        /// Writes a standalone HTML confidence report for an image OCR run.
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="outputPath">Destination HTML path.</param>
        /// <param name="options">Optional OCR options; words are enabled automatically.</param>
        public static void WriteHtmlReport(string imagePath, string outputPath, OcrOptions? options = null)
        {
            OcrResult result = Read(imagePath, (options ?? new OcrOptions()).With(includeWords: true));
            OcrHtmlReport.Write(result, outputPath, title: Path.GetFileName(imagePath));
        }

        /// <summary>
        /// Streams multipage document pages as an <see cref="IAsyncEnumerable{T}"/>.
        /// </summary>
        /// <param name="path">Path to a multipage TIFF (or single-page image).</param>
        /// <param name="options">Optional OCR options.</param>
        /// <param name="progress">Optional progress reporter.</param>
        /// <param name="cancellationToken">Cancellation between pages.</param>
        public static async IAsyncEnumerable<OcrPageResult> ReadDocumentAsyncEnumerable(
            string path,
            OcrOptions? options = null,
            IProgress<OcrProgress>? progress = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            OcrOptions resolved = options ?? new OcrOptions();
            using OcrEngineLease lease = OcrSharedEngineCache.Rent(resolved);
            foreach (OcrPageResult page in lease.Engine.EnumerateDocument(path, progress, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return page;
                await Task.Yield();
            }
        }

        /// <summary>
        /// Re-OCR only dirty regions and merge them into a previous page result.
        /// </summary>
        /// <param name="imagePath">Path to the source image.</param>
        /// <param name="previous">Previous full-page result; may be <see langword="null"/>.</param>
        /// <param name="dirtyRegions">Rectangles that changed and must be re-recognized.</param>
        /// <param name="options">Optional OCR options; words are enabled automatically.</param>
        public static OcrResult ReadIncremental(
            string imagePath,
            OcrResult? previous,
            IReadOnlyList<OcrRect> dirtyRegions,
            OcrOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(dirtyRegions);
            OcrOptions resolved = (options ?? new OcrOptions()).With(includeWords: true);
            var regionResults = new List<OcrResult>(dirtyRegions.Count);
            foreach (OcrRect region in dirtyRegions)
                regionResults.Add(ReadRegion(imagePath, region, resolved));
            return OcrIncremental.Merge(previous, regionResults, dirtyRegions);
        }

        /// <summary>
        /// Returns the native Tesseract version string.
        /// </summary>
        public static string GetNativeVersion()
        {
            TesseractNativeLoader.EnsureLoaded(typeof(NativeMethods).Assembly);
            var ptr = NativeMethods.TessVersion();
            return NativeMethods.PtrToUtf8String(ptr);
        }

        private static string ReadTextCorrected(string imagePath, OcrOptions? options)
        {
            OcrOptions resolved = (options ?? new OcrOptions()).With(applyTextCorrection: true);
            return ReadText(imagePath, resolved);
        }

        private static OcrResult ReadWithConsensus(string imagePath, OcrOptions options)
        {
            OcrResult primary = ReadSinglePass(imagePath, CloneForMode(options, EngineMode.LstmOnly));
            OcrResult secondary = ReadSinglePass(imagePath, CloneForMode(options, EngineMode.TesseractOnly));
            return OcrConsensus.Merge(primary, secondary);
        }

        private static OcrResult ReadSinglePass(string imagePath, OcrOptions options)
            => WithWarmEngine(options, engine => engine.Read(imagePath, options));

        private static OcrResult ReadSinglePass(Stream imageStream, OcrOptions options)
            => WithWarmEngine(options, engine => engine.Read(imageStream, options));

        private static OcrOptions CloneForMode(OcrOptions options, EngineMode mode)
        {
            OcrOptions clone = options.With(includeWords: true);
            clone.EngineMode = mode;
            clone.ConsensusMode = OcrConsensusMode.Single;
            return clone;
        }

        private static T WithWarmEngine<T>(OcrOptions options, Func<OcrEngine, T> action)
        {
            using OcrEngineLease lease = OcrSharedEngineCache.Rent(options);
            return action(lease.Engine);
        }

        private static int CopyStreamToBuffer(Stream input, ref byte[] buffer)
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
    }
}
