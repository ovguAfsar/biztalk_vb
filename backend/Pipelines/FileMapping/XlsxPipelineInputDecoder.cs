using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;

namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class XlsxPipelineInputDecoder
{
    public DecodedPipelineInput Decode(PipelineInput input)
    {
        using var stream = new MemoryStream(
            input.Content,
            writable: false);
        using var workbook = new XLWorkbook(stream);
        IXLWorksheet worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidDataException(
                "XLSX dosyasında çalışma sayfası bulunamadı.");
        IXLRange? usedRange = worksheet.RangeUsed();

        if (usedRange is null)
        {
            throw new InvalidDataException("XLSX dosyası boş.");
        }

        int firstRow = usedRange.RangeAddress.FirstAddress.RowNumber;
        int lastRow = usedRange.RangeAddress.LastAddress.RowNumber;
        int firstColumn = usedRange.RangeAddress.FirstAddress.ColumnNumber;
        int lastColumn = usedRange.RangeAddress.LastAddress.ColumnNumber;
        string[] headers = Enumerable
            .Range(firstColumn, lastColumn - firstColumn + 1)
            .Select(column => worksheet
                .Cell(firstRow, column)
                .GetFormattedString(CultureInfo.InvariantCulture)
                .Trim())
            .ToArray();

        ValidateHeaders(headers);

        var records = new List<Dictionary<string, string>>();
        for (int row = firstRow + 1; row <= lastRow; row++)
        {
            var record = new Dictionary<string, string>(
                headers.Length,
                StringComparer.Ordinal);
            bool hasValue = false;

            for (int index = 0; index < headers.Length; index++)
            {
                string value = worksheet
                    .Cell(row, firstColumn + index)
                    .GetFormattedString(CultureInfo.InvariantCulture);
                record[headers[index]] = value;
                hasValue |= !string.IsNullOrEmpty(value);
            }

            if (hasValue)
            {
                records.Add(record);
            }
        }

        return new DecodedPipelineInput(
            input.FileName,
            PipelineInputFormat.Xlsx,
            JsonSerializer.Serialize(records));
    }

    private static void ValidateHeaders(IReadOnlyList<string> headers)
    {
        if (headers.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidDataException(
                "XLSX başlık satırında boş kolon adı bulunamaz.");
        }

        string? duplicate = headers
            .GroupBy(header => header, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1)
            ?.Key;

        if (duplicate is not null)
        {
            throw new InvalidDataException(
                $"XLSX başlık satırında tekrarlanan kolon var: '{duplicate}'.");
        }
    }
}
