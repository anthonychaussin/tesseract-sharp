using System.Text.RegularExpressions;
using tesseract_sharp.Interop;
using tesseract_sharp.Loader;

namespace tesseract_sharp
{
    /// <summary>
    /// Convenience static OCR helpers.
    /// </summary>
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
            using var engine = new OcrEngine(options ?? new OcrOptions());
            return engine.Read(imagePath);
        }

        /// <summary>
        /// Reads text from the specified image stream and returns a detailed result.
        /// </summary>
        public static OcrResult Read(Stream imageStream, OcrOptions? options = null)
        {
            using var engine = new OcrEngine(options ?? new OcrOptions());
            return engine.Read(imageStream);
        }

        /// <summary>
        /// Reads text from a region of interest in an image file.
        /// </summary>
        public static OcrResult ReadRegion(string imagePath, OcrRect region, OcrOptions? options = null)
        {
            using var engine = new OcrEngine((options ?? new OcrOptions()).With(region: region));
            return engine.ReadRegion(imagePath, region);
        }

        /// <summary>
        /// Reads text from a region of interest in an image stream.
        /// </summary>
        public static OcrResult ReadRegion(Stream imageStream, OcrRect region, OcrOptions? options = null)
        {
            using var engine = new OcrEngine((options ?? new OcrOptions()).With(region: region));
            return engine.ReadRegion(imageStream, region);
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
            using var engine = new OcrEngine((options ?? new OcrOptions()).With(includeWords: true));
            return engine.ReadTable(imagePath);
        }

        /// <summary>
        /// Reconstructs a table heuristically from word bounding boxes.
        /// </summary>
        public static OcrTable ReadTable(Stream imageStream, OcrOptions? options = null)
        {
            using var engine = new OcrEngine((options ?? new OcrOptions()).With(includeWords: true));
            return engine.ReadTable(imageStream);
        }

        /// <summary>
        /// Asynchronously reads a detailed OCR result from an image file.
        /// </summary>
        /// <remarks>
        /// Tesseract recognition is synchronous; work is offloaded with <see cref="Task.Run(System.Action)"/>.
        /// Do not share an <see cref="OcrEngine"/> instance across concurrent tasks.
        /// </remarks>
        public static Task<OcrResult> ReadAsync(string imagePath, OcrOptions? options = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OcrOptions resolved = options ?? new OcrOptions();
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Read(imagePath, resolved);
            }, cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads a detailed OCR result from an image stream.
        /// </summary>
        public static Task<OcrResult> ReadAsync(Stream imageStream, OcrOptions? options = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(imageStream);
            OcrOptions resolved = options ?? new OcrOptions();

            using var ms = new MemoryStream();
            imageStream.CopyTo(ms);
            byte[] buffer = ms.ToArray();

            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var copy = new MemoryStream(buffer, writable: false);
                return Read(copy, resolved);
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
        /// Runs OCR on multiple images in parallel. Each worker uses its own <see cref="OcrEngine"/>.
        /// </summary>
        public static async Task<IReadOnlyList<OcrBatchItem>> Batch(
            IEnumerable<string> imagePaths,
            OcrOptions? options = null,
            int maxDegreeOfParallelism = -1,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(imagePaths);

            string[] paths = imagePaths as string[] ?? imagePaths.ToArray();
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
                            using var engine = new OcrEngine(resolved);
                            return engine.Read(path);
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
            using var engine = new OcrEngine(options ?? new OcrOptions());
            engine.WriteSearchablePdf(imagePath, pdfPath);
        }

        /// <summary>
        /// Writes ALTO XML for an image to a file.
        /// </summary>
        public static void WriteAlto(string imagePath, string outputPath, OcrOptions? options = null)
        {
            using var engine = new OcrEngine((options ?? new OcrOptions()).With(includeAlto: true));
            engine.WriteAlto(imagePath, outputPath);
        }

        /// <summary>
        /// Writes PAGE XML for an image to a file.
        /// </summary>
        public static void WritePageXml(string imagePath, string outputPath, OcrOptions? options = null)
        {
            using var engine = new OcrEngine((options ?? new OcrOptions()).With(includePageXml: true));
            engine.WritePageXml(imagePath, outputPath);
        }

        /// <summary>
        /// Extracts the first valid IBAN from an image.
        /// </summary>
        public static bool TryExtractIban(string imagePath, out string iban, OcrOptions? options = null)
            => OcrExtractors.TryFindIban(ReadText(imagePath, options), out iban);

        /// <summary>
        /// Extracts IBANs from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractIbans(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindIbans(ReadText(imagePath, options));

        /// <summary>
        /// Extracts IBANs from already-recognized text.
        /// </summary>
        public static IReadOnlyList<string> ExtractIbansFromText(string text)
            => OcrExtractors.FindIbans(text);

        /// <summary>
        /// Extracts the first valid SIRET from an image.
        /// </summary>
        public static bool TryExtractSiret(string imagePath, out string siret, OcrOptions? options = null)
            => OcrExtractors.TryFindSiret(ReadText(imagePath, options), out siret);

        /// <summary>
        /// Extracts SIRETs from an image.
        /// </summary>
        public static IReadOnlyList<string> ExtractSirets(string imagePath, OcrOptions? options = null)
            => OcrExtractors.FindSirets(ReadText(imagePath, options));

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
        /// Returns the native Tesseract version string.
        /// </summary>
        public static string GetNativeVersion()
        {
            TesseractNativeLoader.EnsureLoaded(typeof(NativeMethods).Assembly);
            var ptr = NativeMethods.TessVersion();
            return NativeMethods.PtrToUtf8String(ptr);
        }
    }
}
