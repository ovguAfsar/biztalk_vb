using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using MappingStudio.Api.Options;
using MappingStudio.Api.Pipelines.FileMapping;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace MappingStudio.Api.Tests;

public sealed class FileGetterAdapterTests
{
    [Theory]
    [InlineData("input.txt", "text/plain", "maaş sabit genişlikli satır")]
    [InlineData("input.json", "application/json", "{\"amount\":1250}")]
    public async Task GetDataAsync_PreservesTextAndMetadata(
        string fileName,
        string expectedContentType,
        string expectedContent)
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            $"mapping-studio-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            string filePath = Path.Combine(directory, fileName);
            await File.WriteAllTextAsync(
                filePath,
                expectedContent,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            var adapter = new FileGetterAdapter(
                Microsoft.Extensions.Options.Options.Create(
                    new FilePipelineOptions
                {
                    InputFilePath = fileName,
                    OutputFilePath = "output.json"
                }),
                new TestHostEnvironment(directory));

            PipelineInput result = await adapter.GetDataAsync(
                CancellationToken.None);

            Assert.Equal(fileName, result.FileName);
            Assert.Equal(expectedContentType, result.ContentType);
            Assert.Equal(
                expectedContent,
                Encoding.UTF8.GetString(result.Content));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task GetDataAsync_ReadsLocalXlsxAndDecoderProducesJson()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            $"mapping-studio-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        try
        {
            const string fileName = "salary.xlsx";
            string filePath = Path.Combine(directory, fileName);
            using (var workbook = new XLWorkbook())
            {
                IXLWorksheet worksheet = workbook.AddWorksheet("Maaş");
                worksheet.Cell(1, 1).Value = "hesapNo";
                worksheet.Cell(1, 2).Value = "tutar";
                worksheet.Cell(2, 1).Value = "123456";
                worksheet.Cell(2, 2).Value = "1500.25";
                workbook.SaveAs(filePath);
            }

            var adapter = new FileGetterAdapter(
                Microsoft.Extensions.Options.Options.Create(
                    new FilePipelineOptions
                    {
                        InputFilePath = fileName,
                        OutputFilePath = "output.json"
                    }),
                new TestHostEnvironment(directory));
            var decoder = new PipelineInputDecoder(
                new Utf8PipelineInputDecoder(),
                new XlsxPipelineInputDecoder());

            PipelineInput input = await adapter.GetDataAsync(
                CancellationToken.None);
            DecodedPipelineInput decoded = decoder.Decode(input);
            using JsonDocument document =
                JsonDocument.Parse(decoded.RawData);

            Assert.Equal(
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                input.ContentType);
            Assert.Equal(PipelineInputFormat.Xlsx, decoded.SourceFormat);
            Assert.Equal(
                "123456",
                document.RootElement[0]
                    .GetProperty("hesapNo")
                    .GetString());
            Assert.Equal(
                "1500.25",
                document.RootElement[0]
                    .GetProperty("tutar")
                    .GetString());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public TestHostEnvironment(string contentRootPath)
        {
            ContentRootPath = contentRootPath;
            ContentRootFileProvider =
                new PhysicalFileProvider(contentRootPath);
        }

        public string EnvironmentName { get; set; } =
            Environments.Development;

        public string ApplicationName { get; set; } =
            "MappingStudio.Api.Tests";

        public string ContentRootPath { get; set; }

        public IFileProvider ContentRootFileProvider { get; set; }
    }
}
