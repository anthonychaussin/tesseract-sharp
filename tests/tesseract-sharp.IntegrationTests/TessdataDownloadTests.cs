using tesseract_sharp.Core;
using Xunit;
using Xunit.Sdk;

namespace tesseract_sharp.IntegrationTests
{
    public sealed class TessdataDownloadTests
    {
        private static void SkipIfNetworkTestsDisabled()
        {
            string? runNetworkTests = Environment.GetEnvironmentVariable("TESSERACT_SHARP_RUN_NETWORK_TESTS");
            if (!string.Equals(runNetworkTests, "1", StringComparison.Ordinal))
                throw SkipException.ForSkip("Set TESSERACT_SHARP_RUN_NETWORK_TESTS=1 to enable network download tests.");
        }

        [Fact]
        public void ResolveTessdataPath_DownloadsMissingLanguage()
        {
            SkipIfNetworkTestsDisabled();

            string tempDir = Path.Combine(Path.GetTempPath(), $"tessdata-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string resolved = TessdataLocator.ResolveTessdataPath(tempDir, "fra", allowDownload: true);

                string downloadedFile = Path.Combine(resolved, "fra.traineddata");
                Assert.True(File.Exists(downloadedFile));
                Assert.True(new FileInfo(downloadedFile).Length > 0);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void ResolveTessdataPath_DownloadsMultipleLanguages()
        {
            SkipIfNetworkTestsDisabled();

            string tempDir = Path.Combine(Path.GetTempPath(), $"tessdata-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string resolved = TessdataLocator.ResolveTessdataPath(tempDir, "eng+fra", allowDownload: true);

                string engFile = Path.Combine(resolved, "eng.traineddata");
                string fraFile = Path.Combine(resolved, "fra.traineddata");

                Assert.True(File.Exists(engFile));
                Assert.True(File.Exists(fraFile));
                Assert.True(new FileInfo(engFile).Length > 0);
                Assert.True(new FileInfo(fraFile).Length > 0);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
