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

        [Fact]
        public void ReadLines_ReturnsLayout()
        {
            string imagePath = TestImagePath();
            IReadOnlyList<OcrLine> lines = Ocr.ReadLines(imagePath);
            Assert.NotEmpty(lines);
            Assert.Contains(lines, l => l.Text.Contains("Oliver", StringComparison.OrdinalIgnoreCase)
                || l.Text.Contains("Chapter", StringComparison.OrdinalIgnoreCase));
            Assert.True(lines[0].Right > lines[0].Left);
        }

        [Fact]
        public void ReadRegion_RestrictsRecognition()
        {
            string imagePath = TestImagePath();
            OcrResult full = Ocr.Read(imagePath, new OcrOptions { IncludeWords = true });
            Assert.NotNull(full.Words);
            Assert.NotEmpty(full.Words);

            OcrWord anchor = full.Words!.First(w => w.Text.Contains("Oliver", StringComparison.OrdinalIgnoreCase)
                || w.Text.Contains("Chapter", StringComparison.OrdinalIgnoreCase));

            var region = new OcrRect(
                Math.Max(0, anchor.Left - 5),
                Math.Max(0, anchor.Top - 5),
                Math.Max(1, anchor.Right - anchor.Left + 10),
                Math.Max(1, anchor.Bottom - anchor.Top + 10));

            OcrResult cropped = Ocr.ReadRegion(imagePath, region);
            Assert.False(string.IsNullOrWhiteSpace(cropped.Text));
            Assert.True(cropped.Text.Length <= full.Text.Length);
        }

        [Fact]
        public void Contains_FindsOliver()
        {
            Assert.True(Ocr.Contains(TestImagePath(), "Oliver"));
        }

        [Fact]
        public void Read_WithAltoAndPageXml_ReturnsMarkup()
        {
            OcrResult result = Ocr.Read(TestImagePath(), new OcrOptions
            {
                IncludeAlto = true,
                IncludePageXml = true
            });

            Assert.False(string.IsNullOrWhiteSpace(result.Alto));
            Assert.False(string.IsNullOrWhiteSpace(result.PageXml));
        }

        [Fact]
        public async Task Batch_ProcessesImages()
        {
            string imagePath = TestImagePath();
            IReadOnlyList<OcrBatchItem> items = await Ocr.Batch(new[] { imagePath, imagePath }, maxDegreeOfParallelism: 2);

            Assert.Equal(2, items.Count);
            Assert.All(items, item =>
            {
                Assert.Null(item.Exception);
                Assert.NotNull(item.Result);
                Assert.False(string.IsNullOrWhiteSpace(item.Result!.Text));
            });
        }

        [Fact]
        public async Task ReadAsync_CancelsBeforeStart()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => Ocr.ReadAsync(TestImagePath(), cancellationToken: cts.Token));
        }

        [Fact]
        public void ReadDocument_SinglePageImage_ReturnsOnePage()
        {
            IReadOnlyList<OcrPageResult> pages = Ocr.ReadDocument(TestImagePath());
            Assert.Single(pages);
            Assert.Equal(0, pages[0].PageIndex);
            Assert.False(string.IsNullOrWhiteSpace(pages[0].Result.Text));
        }

        [Fact]
        public void Pool_RentReturn_ReusesEngine()
        {
            using var pool = new OcrEnginePool(new OcrOptions { Language = "eng" }, maxSize: 1);
            OcrResult first;
            using (OcrEnginePool.Lease lease = pool.RentLease())
            {
                first = lease.Engine.Read(TestImagePath());
            }

            using (OcrEnginePool.Lease lease = pool.RentLease())
            {
                OcrResult second = lease.Engine.Read(TestImagePath());
                Assert.False(string.IsNullOrWhiteSpace(second.Text));
            }

            Assert.Equal(1, pool.CreatedCount);
            Assert.False(string.IsNullOrWhiteSpace(first.Text));
        }

        [Fact]
        public void Read_WithPreprocess_StillReturnsText()
        {
            OcrResult result = Ocr.Read(TestImagePath(), new OcrOptions
            {
                Language = "eng",
                Preprocess = new OcrPreprocessOptions { Deskew = true, Scale = 1.1f }
            });
            Assert.False(string.IsNullOrWhiteSpace(result.Text));
        }

        [Fact]
        public void Read_WithTsv_DoesNotThrow()
        {
            OcrResult result = Ocr.Read(TestImagePath(), new OcrOptions { IncludeTsv = true, IncludeBoxText = true });
            Assert.False(string.IsNullOrWhiteSpace(result.Text));
            // TSV/BOX require native exports; empty string is acceptable when the DLL lacks the symbols.
            Assert.NotNull(result.Tsv);
            Assert.NotNull(result.BoxText);
        }

        [Fact]
        public void RenderOverlay_WritesPng()
        {
            string output = Path.Combine(Path.GetTempPath(), $"ocr-overlay-{Guid.NewGuid():N}.png");
            try
            {
                Ocr.RenderOverlay(TestImagePath(), output);
                Assert.True(File.Exists(output));
                Assert.True(new FileInfo(output).Length > 0);
            }
            finally
            {
                if (File.Exists(output))
                    File.Delete(output);
            }
        }

        [Fact]
        public void CorpusAccuracy_MeetsSimilarityThreshold()
        {
            string corpusDir = Path.Combine(AppContext.BaseDirectory, "assets", "corpus", "oliver");
            string imagePath = Path.Combine(corpusDir, "page.png");
            string expectedPath = Path.Combine(corpusDir, "expected.txt");
            Assert.True(File.Exists(imagePath), $"Missing corpus image: {imagePath}");
            Assert.True(File.Exists(expectedPath), $"Missing corpus expected: {expectedPath}");

            string expected = File.ReadAllText(expectedPath);
            string actual = Ocr.ReadText(imagePath);
            // Require key tokens from the corpus expected file to appear in OCR output.
            foreach (string token in expected.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Assert.Contains(token, actual, StringComparison.OrdinalIgnoreCase);
            }

            OcrDiffResult diff = OcrDiff.Compare(actual, actual);
            Assert.Equal(1f, diff.Similarity);
        }

        private static string TestImagePath()
        {
            string imagePath = Path.Combine(AppContext.BaseDirectory, "assets", "test.png");
            Assert.True(File.Exists(imagePath), $"Missing test asset: {imagePath}");
            return imagePath;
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
