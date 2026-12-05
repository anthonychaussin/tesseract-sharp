using System.Reflection;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Resolves and provisions tessdata files for the OCR engine.
    /// </summary>
    public static class TessdataLocator
    {
        private static readonly HttpClient HttpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        /// <summary>
        /// Resolves the tessdata directory, optionally using an explicit path.
        /// </summary>
        public static string ResolveTessdataPath(string? explicitPath, string language)
            => ResolveTessdataPath(explicitPath, language, allowDownload: false, TessdataKind.Fast);

        /// <summary>
        /// Resolves the tessdata directory, optionally using an explicit path.
        /// </summary>
        public static string ResolveTessdataPath(string? explicitPath, string language, bool allowDownload)
            => ResolveTessdataPath(explicitPath, language, allowDownload, TessdataKind.Fast);

        /// <summary>
        /// Resolves the tessdata directory for the requested model kind.
        /// </summary>
        /// <param name="explicitPath">Explicit tessdata directory; when set, downloads still use <paramref name="kind"/>.</param>
        /// <param name="language">Language code(s), e.g. <c>eng</c> or <c>fra+eng</c>.</param>
        /// <param name="allowDownload">Allow downloading missing traineddata files.</param>
        /// <param name="kind">Official repository to download from (default <see cref="TessdataKind.Fast"/>).</param>
        public static string ResolveTessdataPath(
            string? explicitPath,
            string language,
            bool allowDownload,
            TessdataKind kind)
        {
            if (string.IsNullOrWhiteSpace(language))
                throw new OcrException("Language must be specified.");

            List<string> languages = ParseLanguages(language);

            if (!string.IsNullOrWhiteSpace(explicitPath))
            {
                Directory.CreateDirectory(explicitPath);
                foreach (string code in languages)
                    EnsureLanguageExists(explicitPath, code, allowPackaged: false, allowDownload, kind);

                return explicitPath;
            }

            string baseDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "YourTesseract",
                KindFolderName(kind));

            Directory.CreateDirectory(baseDir);

            foreach (string code in languages)
                EnsureLanguageExists(baseDir, code, allowPackaged: true, allowDownload, kind);

            return baseDir;
        }

        /// <summary>
        /// Official GitHub raw base URL for the given model kind.
        /// </summary>
        public static string GetRepositoryBaseUrl(TessdataKind kind)
            => kind switch
            {
                TessdataKind.Best => "https://raw.githubusercontent.com/tesseract-ocr/tessdata_best/main/",
                TessdataKind.Standard => "https://raw.githubusercontent.com/tesseract-ocr/tessdata/main/",
                _ => "https://raw.githubusercontent.com/tesseract-ocr/tessdata_fast/main/"
            };

        private static string KindFolderName(TessdataKind kind)
            => kind switch
            {
                TessdataKind.Best => "tessdata-best",
                TessdataKind.Standard => "tessdata",
                _ => "tessdata-fast"
            };

        private static List<string> ParseLanguages(string language)
        {
            var codes = new List<string>();
            foreach (string raw in language.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string code = raw.Trim().ToLowerInvariant();
                if (code.Length == 0)
                    continue;

                if (!IsValidLanguageCode(code))
                    throw new OcrException($"Invalid language code '{raw}'.");

                if (!codes.Contains(code))
                    codes.Add(code);
            }

            if (codes.Count == 0)
                throw new OcrException("No valid language codes were provided.");

            return codes;
        }

        private static bool IsValidLanguageCode(string code)
        {
            foreach (char ch in code)
            {
                if (char.IsLetterOrDigit(ch) || ch == '_')
                    continue;
                return false;
            }

            return true;
        }

        private static void EnsureLanguageExists(
            string tessdataPath,
            string language,
            bool allowPackaged,
            bool allowDownload,
            TessdataKind kind)
        {
            string file = Path.Combine(tessdataPath, $"{language}.traineddata");
            if (File.Exists(file))
                return;

            if (allowPackaged && TryExtractEmbeddedOrPackagedFile($"{language}.traineddata", file))
                return;

            if (allowDownload)
            {
                DownloadLanguageFile(language, file, kind);
                return;
            }

            throw new OcrException($"Language data file not found: {file}");
        }

        private static bool TryExtractEmbeddedOrPackagedFile(string fileName, string destination)
        {
            string assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                                 ?? AppContext.BaseDirectory;

            string packagedPath = Path.Combine(assemblyDir, "tessdata", fileName);
            if (File.Exists(packagedPath))
            {
                File.Copy(packagedPath, destination, overwrite: true);
                return true;
            }

            string contentFilesPath = Path.Combine(AppContext.BaseDirectory, "contentFiles", "any", "any", "tessdata", fileName);
            if (File.Exists(contentFilesPath))
            {
                File.Copy(contentFilesPath, destination, overwrite: true);
                return true;
            }

            return false;
        }

        private static void DownloadLanguageFile(string language, string destination, TessdataKind kind)
        {
            string url = $"{GetRepositoryBaseUrl(kind)}{language}.traineddata";
            string tempFile = destination + ".tmp";

            try
            {
                using HttpResponseMessage response = HttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead)
                    .GetAwaiter()
                    .GetResult();

                if (!response.IsSuccessStatusCode)
                    throw new OcrException($"Failed to download tessdata '{language}' (HTTP {(int)response.StatusCode}) from {kind}.");

                using Stream source = response.Content.ReadAsStream();
                using var target = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None);
                source.CopyTo(target);
            }
            catch (Exception ex) when (ex is not OcrException)
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);

                throw new OcrException($"Failed to download tessdata '{language}' from {url}.", ex);
            }

            if (File.Exists(destination))
                File.Delete(destination);

            File.Move(tempFile, destination);
        }
    }
}
