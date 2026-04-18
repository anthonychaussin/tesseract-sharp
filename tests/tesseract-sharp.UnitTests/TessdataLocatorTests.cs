using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class TessdataLocatorTests
    {
        [Fact]
        public void ResolveTessdataPath_UsesExplicitPath_WithoutDownloading()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"tessdata-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                File.WriteAllBytes(Path.Combine(tempDir, "eng.traineddata"), new byte[] { 1 });
                File.WriteAllBytes(Path.Combine(tempDir, "fra.traineddata"), new byte[] { 1 });

                string resolved = TessdataLocator.ResolveTessdataPath(tempDir, "ENG + fra");

                Assert.Equal(tempDir, resolved);
                Assert.True(File.Exists(Path.Combine(tempDir, "eng.traineddata")));
                Assert.True(File.Exists(Path.Combine(tempDir, "fra.traineddata")));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void ResolveTessdataPath_RejectsInvalidLanguageCodes()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"tessdata-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                var exception = Assert.Throws<OcrException>(() =>
                    TessdataLocator.ResolveTessdataPath(tempDir, "en-g"));

                Assert.Contains("Invalid language code", exception.Message);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
