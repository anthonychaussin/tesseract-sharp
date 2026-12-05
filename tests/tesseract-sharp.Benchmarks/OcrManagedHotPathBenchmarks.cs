using BenchmarkDotNet.Attributes;
using tesseract_sharp.Core;

/// <summary>
/// Managed-only hot paths (no native OCR) — isolates GC / CPU of consensus, forms, PII, tables.
/// </summary>
[MemoryDiagnoser]
[HideColumns("Job", "Error", "StdDev", "Median", "RatioSD")]
public class OcrManagedHotPathBenchmarks
{
    private OcrResult _primary = null!;
    private OcrResult _secondary = null!;
    private OcrResult _formResult = null!;
    private string _piiText = null!;

    [GlobalSetup]
    public void Setup()
    {
        var wordsA = new List<OcrWord>(200);
        var wordsB = new List<OcrWord>(200);
        for (int i = 0; i < 200; i++)
        {
            wordsA.Add(new OcrWord
            {
                Text = "w" + i,
                Confidence = 70 + (i % 20),
                Left = i * 10,
                Top = (i / 20) * 20,
                Right = i * 10 + 8,
                Bottom = (i / 20) * 20 + 14
            });
            wordsB.Add(new OcrWord
            {
                Text = "w" + i,
                Confidence = 75 + (i % 15),
                Left = i * 10 + 1,
                Top = (i / 20) * 20 + 1,
                Right = i * 10 + 9,
                Bottom = (i / 20) * 20 + 15
            });
        }

        _primary = new OcrResult { Text = "primary", Words = wordsA, Confidence = 80 };
        _secondary = new OcrResult { Text = "secondary", Words = wordsB, Confidence = 82 };
        _formResult = new OcrResult
        {
            Text = "Nom : Dupont\nIBAN : FR7612345678901234567890185\nTotal : 42,00",
            Lines =
            [
                new OcrLine { Text = "Nom : Dupont", Left = 0, Top = 0, Right = 100, Bottom = 20 },
                new OcrLine { Text = "IBAN : FR7612345678901234567890185", Left = 0, Top = 20, Right = 300, Bottom = 40 },
                new OcrLine { Text = "Total : 42,00", Left = 0, Top = 40, Right = 120, Bottom = 60 }
            ],
            Words = wordsA
        };
        _piiText = string.Concat(Enumerable.Repeat("mail test@example.com tel 06 12 34 56 78 IBAN FR76 ACCT-000039 7890 185 ", 20));
    }

    [Benchmark]
    public int ConsensusMerge() => OcrConsensus.Merge(_primary, _secondary).Words!.Count;

    [Benchmark]
    public int FormExtract() => OcrFormExtractor.Extract(_formResult).Fields.Count;

    [Benchmark]
    public int PiiRedact() => OcrPiiRedactor.Redact(_piiText).Matches.Count;

    [Benchmark]
    public int TableBuild() => OcrTableBuilder.Build(_primary.Words!).Cells.Count;

    [Benchmark]
    public int IncrementalMerge()
    {
        OcrResult merged = OcrIncremental.Merge(
            _primary,
            [_secondary],
            [new OcrRect(0, 0, 200, 40)]);
        return merged.Words!.Count;
    }
}
