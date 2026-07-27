using MappingStudio.Api.Options;
using MappingStudio.Api.Pipelines.FileMapping;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace MappingStudio.Api.Tests;

public sealed class FileSenderAdapterTests
{
    [Fact]
    public async Task SendAsync_WritesFileContentAsFixedWidthText()
    {
        var temporaryDirectory = Path.Combine(
            Path.GetTempPath(),
            $"mapping-studio-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            var options = Microsoft.Extensions.Options.Options.Create(
                new FilePipelineOptions
            {
                InputFilePath = "Input/input.json",
                OutputFilePath = "Output/output.json"
            });
            var environment = new TestHostEnvironment
            {
                ContentRootPath = temporaryDirectory
            };
            var sender = new FileSenderAdapter(options, environment);
            var expectedContent = "H123\nD456\nF001";

            await sender.SendAsync(
                "mtv.txt",
                new Dictionary<string, object?>
                {
                    ["fileContent"] = expectedContent
                },
                CancellationToken.None);

            var outputPath = Path.Combine(
                temporaryDirectory,
                "Output",
                "mtv.output.txt");
            Assert.True(File.Exists(outputPath));
            Assert.Equal(
                expectedContent,
                await File.ReadAllTextAsync(outputPath));
            Assert.False(File.Exists(Path.ChangeExtension(
                outputPath,
                ".json")));
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";

        public string ApplicationName { get; set; } = "MappingStudio.Api.Tests";

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; }
            = new NullFileProvider();
    }
}
