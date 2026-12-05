namespace tesseract_sharp.Core
{
    /// <summary>
    /// Helpers to materialize Tesseract user-words / user-patterns files.
    /// </summary>
    public static class OcrUserDictionary
    {
        public static string WriteWords(IEnumerable<string> words, string? directory = null)
            => WriteLines(words, directory, "user-words.txt");

        public static string WritePatterns(IEnumerable<string> patterns, string? directory = null)
            => WriteLines(patterns, directory, "user-patterns.txt");

        public static void ApplyTo(OcrOptions options, IEnumerable<string>? words = null, IEnumerable<string>? patterns = null)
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
            File.WriteAllLines(path, lines.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()));
            return path;
        }
    }
}