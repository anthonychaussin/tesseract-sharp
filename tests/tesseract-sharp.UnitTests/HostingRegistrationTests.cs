using Microsoft.Extensions.DependencyInjection;
using tesseract_sharp;
using tesseract_sharp.Core;
using tesseract_sharp.Hosting;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class HostingRegistrationTests
    {
        [Fact]
        public void AddTesseractOcr_RegistersPoolAndOptions()
        {
            var services = new ServiceCollection();
            services.AddTesseractOcr(poolSize: 2, options => options.Language = "eng");

            using ServiceProvider provider = services.BuildServiceProvider();
            OcrEnginePool pool = provider.GetRequiredService<OcrEnginePool>();
            Assert.Equal(2, pool.MaxSize);

            Microsoft.Extensions.Options.IOptions<OcrOptions> options =
                provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<OcrOptions>>();
            Assert.Equal("eng", options.Value.Language);
        }
    }
}
