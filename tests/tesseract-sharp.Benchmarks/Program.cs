using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using tesseract_sharp;
using tesseract_sharp.Core;

BenchmarkRunner.Run<OcrBenchmarks>();

[MemoryDiagnoser]
public class OcrBenchmarks
{
    private string _imagePath = null!;
    private OcrOptions _options = null!;
    private OcrEnginePool _pool = null!;

    [GlobalSetup]
    public void Setup()
    {
        _imagePath = Path.Combine(AppContext.BaseDirectory, "assets", "test.png");
        _options = new OcrOptions { Language = "eng" };
        _pool = new OcrEnginePool(_options, maxSize: 2);
    }

    [GlobalCleanup]
    public void Cleanup() => _pool.Dispose();

    [Benchmark]
    public string Read() => Ocr.ReadText(_imagePath, _options);

    [Benchmark]
    public async Task<int> BatchTwo()
    {
        IReadOnlyList<OcrBatchItem> items = await Ocr.Batch([_imagePath, _imagePath], _options, maxDegreeOfParallelism: 2);
        return items.Count;
    }

    [Benchmark]
    public string PoolRentRead()
    {
        using OcrEnginePool.Lease lease = _pool.RentLease();
        return lease.Engine.Read(_imagePath).Text;
    }

    [Benchmark]
    public string NoPoolNewEngine()
    {
        using var engine = new OcrEngine(_options);
        return engine.Read(_imagePath).Text;
    }
}
