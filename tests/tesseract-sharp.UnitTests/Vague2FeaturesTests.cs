using System.Text;
using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class Vague2FeaturesTests
    {
        [Fact]
        public void FormExtractor_ParsesColonPairs()
        {
            var result = new OcrResult
            {
                Text = "Nom : Dupont\nIBAN : FR7612345678901234567890185"
            };
            OcrFormResult form = OcrFormExtractor.Extract(result);
            Assert.Contains(form.Fields, f => f.Key.Contains("Nom", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(form.Fields, f => f.Key.Contains("IBAN", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void Consensus_PrefersHigherConfidenceWords()
        {
            var a = new OcrResult
            {
                Text = "hello",
                Words = new[]
                {
                    new OcrWord { Text = "hello", Confidence = 60, Left = 0, Top = 0, Right = 40, Bottom = 20 }
                }
            };
            var b = new OcrResult
            {
                Text = "hallo",
                Words = new[]
                {
                    new OcrWord { Text = "hallo", Confidence = 90, Left = 1, Top = 1, Right = 41, Bottom = 21 }
                }
            };
            OcrResult merged = OcrConsensus.Merge(a, b);
            Assert.Equal("hallo", merged.Words![0].Text);
        }

        [Fact]
        public void PiiRedactor_MasksIbanEmailPhone()
        {
            string text = "mail test@example.com tel 06 12 34 56 78 IBAN FR76 ACCT-000039 7890 185";
            OcrPiiRedaction redacted = OcrPiiRedactor.Redact(text);
            Assert.DoesNotContain("test@example.com", redacted.Text);
            Assert.DoesNotContain("06 12 34 56 78", redacted.Text);
            Assert.True(redacted.Matches.Count >= 2);
        }

        [Fact]
        public void Signing_RoundTrips()
        {
            var result = new OcrResult { Text = "facture 42", Confidence = 88 };
            OcrSignedResult signed = OcrResultSigning.Sign(result, "secret-key");
            Assert.True(OcrResultSigning.Verify(signed, "secret-key"));
            Assert.False(OcrResultSigning.Verify(signed, "wrong-key"));
        }

        [Fact]
        public void InputPolicy_RejectsOversizedBytes()
        {
            var policy = new OcrInputPolicy { MaxBytes = 8 };
            var ex = Assert.Throws<OcrException>(() => policy.ValidateBytes(100));
            Assert.Equal("InputRejected", ex.Code);
        }

        [Fact]
        public void Incremental_MergesDirtyRegion()
        {
            var previous = new OcrResult
            {
                Text = "AAA BBB",
                Words = new[]
                {
                    new OcrWord { Text = "AAA", Confidence = 90, Left = 0, Top = 0, Right = 30, Bottom = 20 },
                    new OcrWord { Text = "BBB", Confidence = 90, Left = 40, Top = 0, Right = 70, Bottom = 20 }
                }
            };
            var regionResult = new OcrResult
            {
                Text = "CCC",
                Words = new[]
                {
                    new OcrWord { Text = "CCC", Confidence = 95, Left = 40, Top = 0, Right = 70, Bottom = 20 }
                }
            };
            OcrResult merged = OcrIncremental.Merge(previous, new[] { regionResult }, new[] { new OcrRect(35, 0, 40, 25) });
            Assert.Contains(merged.Words!, w => w.Text == "AAA");
            Assert.Contains(merged.Words!, w => w.Text == "CCC");
            Assert.DoesNotContain(merged.Words!, w => w.Text == "BBB");
        }

        [Fact]
        public void UserDictionary_WritesFile()
        {
            string path = OcrUserDictionary.WriteWords(new[] { "Tesseract", "Leptonica" });
            Assert.True(File.Exists(path));
            string content = File.ReadAllText(path);
            Assert.Contains("Tesseract", content);
        }

        [Fact]
        public void HtmlReport_WritesFile()
        {
            string path = Path.Combine(Path.GetTempPath(), "ocr-report-" + Guid.NewGuid().ToString("N") + ".html");
            try
            {
                OcrHtmlReport.Write(new OcrResult
                {
                    Text = "Hello",
                    Confidence = 91,
                    Words = new[]
                    {
                        new OcrWord { Text = "Hello", Confidence = 91, Left = 0, Top = 0, Right = 40, Bottom = 20 }
                    }
                }, path);
                Assert.True(File.Exists(path));
                Assert.Contains("Hello", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void Audit_CapturesHash()
        {
            string path = Path.Combine(Path.GetTempPath(), "ocr-audit-" + Guid.NewGuid().ToString("N") + ".bin");
            try
            {
                File.WriteAllBytes(path, Encoding.UTF8.GetBytes("abc"));
                OcrAuditInfo audit = OcrAudit.Capture(path, new OcrOptions { Language = "eng" }, "5.5.5");
                Assert.False(string.IsNullOrWhiteSpace(audit.ImageSha256));
                Assert.Equal(64, audit.ImageSha256.Length);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}