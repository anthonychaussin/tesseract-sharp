using tesseract_sharp.Core;
using tesseract_sharp.Loader;
using Xunit;
using System.Runtime.InteropServices;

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
