namespace tesseract_sharp.Core
{
    /// <summary>
    /// Helpers to materialize Tesseract user-words / user-patterns lexicon files.
    /// </summary>
    public static class OcrUserDictionary
    {
        /// <summary>
        /// Writes one word per line to a temporary (or specified) lexicon file.
        /// </summary>
        /// <param name="words">Vocabulary entries.</param>
        /// <param name="directory">Optional target directory; defaults under the system temp path.</param>
        /// <returns>Absolute path of the written file.</returns>
        public static string WriteWords(IEnumerable<string> words, string? directory = null)
            => WriteLines(words, directory, "user-words.txt");

        /// <summary>
        /// Writes one pattern per line to a temporary (or specified) patterns file.
        /// </summary>
        /// <param name="patterns">Tesseract user-pattern entries.</param>
        /// <param name="directory">Optional target directory; defaults under the system temp path.</param>
        /// <returns>Absolute path of the written file.</returns>
        public static string WritePatterns(IEnumerable<string> patterns, string? directory = null)
            => WriteLines(patterns, directory, "user-patterns.txt");

        /// <summary>
        /// Writes lexicon files and assigns <see cref="OcrOptions.UserWordsPath"/> / <see cref="OcrOptions.UserPatternsPath"/>.
        /// </summary>
        public static void ApplyTo(
            OcrOptions options,
            IEnumerable<string>? words = null,
            IEnumerable<string>? patterns = null)
        {
            ArgumentNullException.ThrowIfNull(options);
            if (words is not null)
                options.UserWordsPath = WriteWords(words);
            if (patterns is not null)
                options.UserPatternsPath = WritePatterns(patterns);
        }

        private static string WriteLines(IEnumerable<string> lines, string? directory, string fileName)
        {
            ArgumentNullException.ThrowIfNull(lines);
            string dir = directory ?? Path.Combine(Path.GetTempPath(), "tesseract-sharp-lexicon");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, fileName);
            File.WriteAllLines(
                path,
                lines.Where(static l => !string.IsNullOrWhiteSpace(l)).Select(static l => l.Trim()));
            return path;
        }
    }
}
