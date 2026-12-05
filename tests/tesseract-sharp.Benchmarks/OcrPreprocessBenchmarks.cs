using BenchmarkDotNet.Attributes;
using tesseract_sharp;
using tesseract_sharp.Core;

/// <summary>
/// Isolates adaptive preprocess cost/benefit on a warm engine.
/// </summary>
[MemoryDiagnoser]
[HideColumns("Job", "Error", "StdDev", "Median", "RatioSD")]
public class OcrPreprocessBenchmarks
{
    private string _imagePath = null!;
    private OcrOptions _withPreprocess = null!;
    private OcrOptions _noPreprocess = null!;

    [GlobalSetup]
    public void Setup()
    {
        _imagePath = Path.Combine(AppContext.BaseDirectory, "assets", "test.png");
        _withPreprocess = new OcrOptions
        {
            Language = "eng",
            Preprocess = OcrPreprocessOptions.Auto
        };
        _noPreprocess = new OcrOptions
        {
            Language = "eng",
            Preprocess = null
        };

        // Warm shared caches / native loader once.
        _ = Ocr.ReadText(_imagePath, _withPreprocess);
        _ = Ocr.ReadText(_imagePath, _noPreprocess);
    }

    [Benchmark(Baseline = true)]
    public string WithoutPreprocess() => Ocr.ReadText(_imagePath, _noPreprocess);

    [Benchmark]
    public string WithAdaptivePreprocess() => Ocr.ReadText(_imagePath, _withPreprocess);
}
