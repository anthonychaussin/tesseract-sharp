using BenchmarkDotNet.Attributes;
using tesseract_sharp;
using tesseract_sharp.Core;

/// <summary>
/// End-to-end OCR benchmarks (native Tesseract dominates time; MemoryDiagnoser tracks managed allocs).
/// </summary>
[MemoryDiagnoser]
[HideColumns("Job", "Error", "StdDev", "Median", "RatioSD")]
public class OcrEngineBenchmarks
{
    private string _imagePath = null!;
    private string _corpusPath = null!;
    private OcrOptions _options = null!;
    private OcrOptions _layoutOptions = null!;
    private OcrEnginePool _pool = null!;

    [GlobalSetup]
    public void Setup()
    {
        _imagePath = Path.Combine(AppContext.BaseDirectory, "assets", "test.png");
        _corpusPath = Path.Combine(AppContext.BaseDirectory, "assets", "corpus", "oliver", "page.png");
        if (!File.Exists(_corpusPath))
            _corpusPath = _imagePath;

        _options = new OcrOptions { Language = "eng" };
        _layoutOptions = new OcrOptions
        {
            Language = "eng",
            IncludeWords = true,
            IncludeLines = true
        };
        _pool = new OcrEnginePool(_options, maxSize: 2);
    }

    [GlobalCleanup]
    public void Cleanup() => _pool.Dispose();

    [Benchmark(Baseline = true)]
    public string ReadText_Static() => Ocr.ReadText(_imagePath, _options);

    [Benchmark]
    public string Read_WithLayout() => Ocr.Read(_imagePath, _layoutOptions).Text;

    [Benchmark]
    public string Read_Corpus() => Ocr.ReadText(_corpusPath, _options);

    [Benchmark]
    public string PoolRentRead()
    {
        using OcrEngineLease lease = _pool.RentLease();
        return lease.Engine.Read(_imagePath).Text;
    }

    [Benchmark]
    public string NoPoolNewEngine()
    {
        using var engine = new OcrEngine(_options);
        return engine.Read(_imagePath).Text;
    }

    [Benchmark]
    public async Task<int> BatchTwo()
    {
        IReadOnlyList<OcrBatchItem> items = await Ocr.Batch([_imagePath, _imagePath], _options, maxDegreeOfParallelism: 2);
        return items.Count;
    }
}
