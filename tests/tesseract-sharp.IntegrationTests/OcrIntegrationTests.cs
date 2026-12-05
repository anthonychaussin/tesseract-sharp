using tesseract_sharp.Core;
using tesseract_sharp.Loader;
using Xunit;
using System.Runtime.InteropServices;
using tesseract_sharp;

namespace tesseract_sharp.IntegrationTests
{
    public sealed class OcrIntegrationTests
    {
        [Fact]
        public void GetNativeVersion_ReturnsValue()
        {
            string version = Ocr.GetNativeVersion();
            Assert.False(string.IsNullOrWhiteSpace(version));
        }

        [Fact]
        public void ReadText_FromStream_ReturnsValue()
        {
            string imagePath = Path.Combine(
                AppContext.BaseDirectory,
                "assets",
                "test.png");

            Assert.True(File.Exists(imagePath), $"Missing test asset: {imagePath}");

            using var stream = File.OpenRead(imagePath);
            string text = Ocr.ReadText(stream);
            Assert.False(string.IsNullOrWhiteSpace(text));
        }

        [Fact]
        public void Read_WithIncludeWords_ReturnsWordBoxes()
        {
            string imagePath = Path.Combine(AppContext.BaseDirectory, "assets", "test.png");
            Assert.True(File.Exists(imagePath), $"Missing test asset: {imagePath}");

            using var engine = new OcrEngine(new OcrOptions
            {
                Language = "eng",
                IncludeWords = true
            });

            OcrResult result = engine.Read(imagePath);

            Assert.False(string.IsNullOrWhiteSpace(result.Text));
            Assert.NotNull(result.Words);
            Assert.NotEmpty(result.Words);
            Assert.Contains(result.Words, w => w.Text.Contains("Oliver", StringComparison.OrdinalIgnoreCase)
                || w.Text.Contains("Chapter", StringComparison.OrdinalIgnoreCase));
            Assert.True(result.Words![0].Right > result.Words[0].Left);
            Assert.True(result.Words[0].Bottom > result.Words[0].Top);
        }

        [Fact]
        public void Read_WithFontAttributes_RequiresModernRuntimeOrWorks()
        {
            string imagePath = Path.Combine(AppContext.BaseDirectory, "assets", "test.png");
            Assert.True(File.Exists(imagePath), $"Missing test asset: {imagePath}");

            string version = Ocr.GetNativeVersion();
            bool supportsFontAttributes = IsAtLeastVersion(version, 5, 5, 5);

            if (!supportsFontAttributes)
            {
                var ex = Assert.Throws<OcrException>(() =>
                    new OcrEngine(new OcrOptions
                    {
                        Language = "eng",
                        EstimateFontAttributes = true
                    }));
                Assert.Contains("lstm_font_attributes", ex.Message, StringComparison.Ordinal);
                return;
            }

            using var engine = new OcrEngine(new OcrOptions
            {
                Language = "eng",
                EstimateFontAttributes = true,
                IncludeHocr = true
            });

            OcrResult result = engine.Read(imagePath);
            Assert.NotNull(result.Words);
            Assert.NotEmpty(result.Words);
            Assert.All(result.Words!, w => Assert.NotNull(w.FontAttributes));
            Assert.False(string.IsNullOrWhiteSpace(result.Hocr));
        }

        private static bool IsAtLeastVersion(string version, int major, int minor, int patch)
        {
            // Native strings look like "5.5.2" or "5.5.5-..."
            string numeric = new string(version.TakeWhile(ch => char.IsDigit(ch) || ch == '.').ToArray());
            string[] parts = numeric.Split('.', StringSplitOptions.RemoveEmptyEntries);
            int vMajor = parts.Length > 0 && int.TryParse(parts[0], out int m) ? m : 0;
            int vMinor = parts.Length > 1 && int.TryParse(parts[1], out int n) ? n : 0;
            int vPatch = parts.Length > 2 && int.TryParse(parts[2], out int p) ? p : 0;

            if (vMajor != major)
                return vMajor > major;
            if (vMinor != minor)
                return vMinor > minor;
            return vPatch >= patch;
        }

        [Fact]
        public void Tessdata_DownloadIsOptIn()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"tessdata-test-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                var ex = Assert.Throws<OcrException>(
                    () => tesseract_sharp.Core.TessdataLocator.ResolveTessdataPath(tempDir, "zzz", allowDownload: false));

                Assert.Contains("Language data file not found", ex.Message, StringComparison.Ordinal);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void Loader_ReportsCurrentRid()
        {
            string rid = TesseractNativeLoader.GetCurrentRidFolderForTesting();

            if (OperatingSystem.IsWindows())
            {
                Assert.Contains(rid, new[] { "win-x64", "win-arm64" });
                return;
            }

            if (OperatingSystem.IsLinux())
            {
                Assert.Contains(rid, new[] { "linux-x64", "linux-arm64" });
                return;
            }

            if (OperatingSystem.IsMacOS())
            {
                Assert.Contains(rid, new[] { "osx-x64", "osx-arm64" });
                return;
            }

            Assert.Fail($"Unsupported OS for RID test: {RuntimeInformation.OSDescription}");
        }
    }
}
