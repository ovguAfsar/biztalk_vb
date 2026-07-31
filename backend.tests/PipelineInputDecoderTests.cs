using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using MappingStudio.Api.Pipelines.FileMapping;
using Xunit;

namespace MappingStudio.Api.Tests;

public sealed class PipelineInputDecoderTests
{
    private readonly PipelineInputDecoder _decoder =
        new(
            new Utf8PipelineInputDecoder(),
            new XlsxPipelineInputDecoder());

    [Fact]
    public void Decode_JsonPreservesExistingJsonFlow()
    {
        const string json =
            """[{"subeKodu":"001","tutar":"00000000001500.00"}]""";
        var input = new PipelineInput(
            "salary.json",
            "application/json",
            Encoding.UTF8.GetBytes(json));

        DecodedPipelineInput decoded = _decoder.Decode(input);
        JsonElement converted =
            new RawDataJsonConverter().Convert(decoded.RawData);

        Assert.Equal(PipelineInputFormat.Json, decoded.SourceFormat);
        Assert.Equal(json, decoded.RawData);
        Assert.Equal(
            "001",
            converted[0].GetProperty("subeKodu").GetString());
        Assert.Equal(
            "00000000001500.00",
            converted[0].GetProperty("tutar").GetString());
    }

    [Fact]
    public void Decode_TextPreservesUtf8ContentAndRemovesBom()
    {
        const string text = "Maaş sabit genişlikli satır";
        byte[] content = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(text))
            .ToArray();
        var input = new PipelineInput(
            "salary.txt",
            "text/plain; charset=utf-8",
            content);

        DecodedPipelineInput decoded = _decoder.Decode(input);

        Assert.Equal(PipelineInputFormat.Text, decoded.SourceFormat);
        Assert.Equal(text, decoded.RawData);
    }

    [Fact]
    public void Decode_XlsxConvertsFirstWorksheetToJsonRecords()
    {
        byte[] content;
        using (var workbook = new XLWorkbook())
        {
            IXLWorksheet worksheet = workbook.AddWorksheet("Maaş");
            worksheet.Cell(1, 1).Value = "subeKodu";
            worksheet.Cell(1, 2).Value = "tutar";
            worksheet.Cell(2, 1).Value = "001";
            worksheet.Cell(2, 2).Value = "1500.25";

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            content = stream.ToArray();
        }

        var input = new PipelineInput(
            "salary.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            content);

        DecodedPipelineInput decoded = _decoder.Decode(input);
        using JsonDocument document =
            JsonDocument.Parse(decoded.RawData);

        Assert.Equal(PipelineInputFormat.Xlsx, decoded.SourceFormat);
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        Assert.Equal(
            "001",
            document.RootElement[0]
                .GetProperty("subeKodu")
                .GetString());
        Assert.Equal(
            "1500.25",
            document.RootElement[0]
                .GetProperty("tutar")
                .GetString());
    }

    [Fact]
    public void Decode_RejectsUnsupportedFileType()
    {
        var input = new PipelineInput(
            "salary.xls",
            "application/octet-stream",
            [1, 2, 3]);

        Assert.Throws<NotSupportedException>(
            () => _decoder.Decode(input));
    }
}
