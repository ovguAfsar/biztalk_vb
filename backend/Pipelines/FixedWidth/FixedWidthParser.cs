using MappingStudio.Api.Models;

namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Library katmanlarını kullanarak ham sabit genişlikli metni ayrıştırır.
/// Fiziksel pozisyonlar Library'de 1-based, C# substring indeksi ise 0-based'dir.
/// </summary>
public sealed class FixedWidthParser : IFixedWidthParser
{
    public FixedWidthParseResult Parse(
        string rawData,
        FixedWidthPatternLibraryDocument library)
    {
        var errors = new List<string>();
        var lines = GetLines(rawData, errors);
        var headers = new List<IReadOnlyDictionary<string, string>>();
        var data = new List<IReadOnlyDictionary<string, string>>();
        var footers = new List<IReadOnlyDictionary<string, string>>();

        switch (library.LayoutMode.Trim().ToLowerInvariant())
        {
            case "data-only":
                ParseDataOnly(
                    lines,
                    library.Layers.Data,
                    library.InstitutionCodeLocator,
                    data,
                    errors);
                break;

            case "separate-lines":
                ParseSeparateLines(
                    lines,
                    library.Layers,
                    library.InstitutionCodeLocator,
                    headers,
                    data,
                    footers,
                    errors);
                break;

            case "inline-envelope":
                ParseInlineEnvelope(
                    lines,
                    library.Layers,
                    library.InstitutionCodeLocator,
                    headers,
                    data,
                    footers,
                    errors);
                break;

            default:
                errors.Add(
                    $"Unsupported layout mode '{library.LayoutMode}'.");
                break;
        }

        var institutionCode = ExtractInstitutionCode(
            library.InstitutionCodeLocator,
            headers,
            data,
            footers,
            errors);

        if (errors.Count > 0)
        {
            throw new FixedWidthParseException(errors);
        }

        return new FixedWidthParseResult
        {
            LibraryId = library.Id,
            PatternType = library.PatternType,
            Variant = library.Variant,
            InstitutionCode = institutionCode,
            HeaderRecords = headers,
            DataRecords = data,
            FooterRecords = footers
        };
    }

    private static IReadOnlyList<string> GetLines(
        string rawData,
        ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(rawData))
        {
            errors.Add("Input file is empty.");
            return [];
        }

        var normalized = rawData
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        var lines = normalized.Split('\n').ToList();

        // Dosyanın sonundaki tek satır sonu boş kayıt sayılmaz.
        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        for (var index = 0; index < lines.Count; index++)
        {
            if (lines[index].Length == 0)
            {
                errors.Add($"Physical line {index + 1} is empty.");
            }
        }

        return lines;
    }

    private static void ParseDataOnly(
        IReadOnlyList<string> lines,
        FixedWidthLayerDocument dataLayer,
        FixedWidthFieldLocatorDocument? institutionLocator,
        ICollection<IReadOnlyDictionary<string, string>> data,
        ICollection<string> errors)
    {
        ValidateOccurrenceCount("data", lines.Count, dataLayer, errors);

        for (var index = 0; index < lines.Count; index++)
        {
            ParseAndAdd(
                lines[index],
                "data",
                index + 1,
                dataLayer,
                institutionLocator,
                data,
                errors);
        }
    }

    private static void ParseSeparateLines(
        IReadOnlyList<string> lines,
        FixedWidthPatternLayersDocument layers,
        FixedWidthFieldLocatorDocument? institutionLocator,
        ICollection<IReadOnlyDictionary<string, string>> headers,
        ICollection<IReadOnlyDictionary<string, string>> data,
        ICollection<IReadOnlyDictionary<string, string>> footers,
        ICollection<string> errors)
    {
        var headerCount = layers.Header is null ? 0 : 1;
        var footerCount = layers.Footer is null ? 0 : 1;
        var dataCount = lines.Count - headerCount - footerCount;

        if (dataCount < 0)
        {
            errors.Add("Input does not contain the required file layers.");
            return;
        }

        if (layers.Header is not null && lines.Count > 0)
        {
            ParseAndAdd(
                lines[0],
                "header",
                1,
                layers.Header,
                institutionLocator,
                headers,
                errors);
        }

        ValidateOccurrenceCount("data", dataCount, layers.Data, errors);
        for (var index = 0; index < dataCount; index++)
        {
            var physicalLineIndex = headerCount + index;
            ParseAndAdd(
                lines[physicalLineIndex],
                "data",
                physicalLineIndex + 1,
                layers.Data,
                institutionLocator,
                data,
                errors);
        }

        if (layers.Footer is not null && lines.Count > headerCount)
        {
            var footerLineIndex = lines.Count - 1;
            ParseAndAdd(
                lines[footerLineIndex],
                "footer",
                footerLineIndex + 1,
                layers.Footer,
                institutionLocator,
                footers,
                errors);
        }
    }

    private static void ParseInlineEnvelope(
        IReadOnlyList<string> lines,
        FixedWidthPatternLayersDocument layers,
        FixedWidthFieldLocatorDocument? institutionLocator,
        ICollection<IReadOnlyDictionary<string, string>> headers,
        ICollection<IReadOnlyDictionary<string, string>> data,
        ICollection<IReadOnlyDictionary<string, string>> footers,
        ICollection<string> errors)
    {
        if (layers.Header is null || layers.Footer is null)
        {
            errors.Add(
                "Inline-envelope layout requires header and footer layers.");
            return;
        }

        ValidateOccurrenceCount("data", lines.Count, layers.Data, errors);
        var expectedLength =
            layers.Header.Length + layers.Data.Length + layers.Footer.Length;

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            if (line.Length != expectedLength)
            {
                errors.Add(
                    $"Physical line {index + 1} expects length "
                    + $"{expectedLength} but received {line.Length}.");
                continue;
            }

            var headerText = line[..layers.Header.Length];
            var dataText = line.Substring(
                layers.Header.Length,
                layers.Data.Length);
            var footerText = line.Substring(
                layers.Header.Length + layers.Data.Length,
                layers.Footer.Length);

            ParseAndAdd(
                headerText,
                "header",
                index + 1,
                layers.Header,
                institutionLocator,
                headers,
                errors);
            ParseAndAdd(
                dataText,
                "data",
                index + 1,
                layers.Data,
                institutionLocator,
                data,
                errors);
            ParseAndAdd(
                footerText,
                "footer",
                index + 1,
                layers.Footer,
                institutionLocator,
                footers,
                errors);
        }
    }

    private static void ParseAndAdd(
        string line,
        string layerName,
        int physicalLineNumber,
        FixedWidthLayerDocument layer,
        FixedWidthFieldLocatorDocument? institutionLocator,
        ICollection<IReadOnlyDictionary<string, string>> destination,
        ICollection<string> errors)
    {
        if (line.Length != layer.Length)
        {
            errors.Add(
                $"Physical line {physicalLineNumber} layer '{layerName}' "
                + $"expects length {layer.Length} but received {line.Length}.");
            return;
        }

        var values = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var field in layer.Fields)
        {
            // Library 1-based olduğu için C# başlangıç indeksi bir azaltılır.
            var rawValue = line.Substring(
                field.StartPosition - 1,
                field.Length);
            var value = ApplyTrim(rawValue, field.TrimMode);
            values[field.Name] = value;

            ValidateFieldValue(
                value,
                field,
                layerName,
                physicalLineNumber,
                institutionLocator,
                errors);
        }

        destination.Add(values);
    }

    private static void ValidateFieldValue(
        string value,
        FixedWidthFieldDocument field,
        string layerName,
        int physicalLineNumber,
        FixedWidthFieldLocatorDocument? institutionLocator,
        ICollection<string> errors)
    {
        var fieldPath =
            $"Physical line {physicalLineNumber} {layerName}.{field.Name}";

        var isInstitutionCode = institutionLocator is not null
            && institutionLocator.Layer.Equals(
                layerName,
                StringComparison.OrdinalIgnoreCase)
            && institutionLocator.FieldName.Equals(
                field.Name,
                StringComparison.OrdinalIgnoreCase);
        if (field.Required
            && !isInstitutionCode
            && string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{fieldPath} is required.");
        }

        // allowedValues varsa parser listedeki bütün değerleri kabul eder;
        // fixedValue bu durumda writer'ın varsayılan üreteceği değerdir.
        if (field.AllowedValues is not { Count: > 0 }
            && field.FixedValue is not null
            && !string.Equals(
                value,
                field.FixedValue,
                StringComparison.Ordinal))
        {
            errors.Add(
                $"{fieldPath} expects fixed value '{field.FixedValue}' "
                + $"but received '{value}'.");
        }

        if (field.AllowedValues is { Count: > 0 }
            && !field.AllowedValues.Contains(
                value,
                StringComparer.Ordinal))
        {
            errors.Add(
                $"{fieldPath} must be one of "
                + $"[{string.Join(", ", field.AllowedValues)}] "
                + $"but received '{value}'.");
        }
    }

    private static void ValidateOccurrenceCount(
        string layerName,
        int count,
        FixedWidthLayerDocument layer,
        ICollection<string> errors)
    {
        if (count < layer.MinOccurrences)
        {
            errors.Add(
                $"Layer '{layerName}' requires at least "
                + $"{layer.MinOccurrences} record(s), but received {count}.");
        }

        if (layer.MaxOccurrences.HasValue
            && count > layer.MaxOccurrences.Value)
        {
            errors.Add(
                $"Layer '{layerName}' allows at most "
                + $"{layer.MaxOccurrences.Value} record(s), "
                + $"but received {count}.");
        }
    }

    private static string? ExtractInstitutionCode(
        FixedWidthFieldLocatorDocument? locator,
        IReadOnlyList<IReadOnlyDictionary<string, string>> headers,
        IReadOnlyList<IReadOnlyDictionary<string, string>> data,
        IReadOnlyList<IReadOnlyDictionary<string, string>> footers,
        ICollection<string> errors)
    {
        if (locator is null)
        {
            return null;
        }

        var records = locator.Layer.Trim().ToLowerInvariant() switch
        {
            "header" => headers,
            "data" => data,
            "footer" => footers,
            _ => []
        };

        var values = records
            .Where(record => record.ContainsKey(locator.FieldName))
            .Select(record => record[locator.FieldName])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (values.Count == 0)
        {
            return null;
        }

        if (values.Count > 1)
        {
            errors.Add(
                $"Input contains multiple institution codes: "
                + $"{string.Join(", ", values)}.");
            return null;
        }

        return values[0];
    }

    private static string ApplyTrim(string value, string? trimMode)
    {
        return trimMode?.Trim().ToLowerInvariant() switch
        {
            "none" => value,
            "left" => value.TrimStart(),
            "right" => value.TrimEnd(),
            _ => value.Trim()
        };
    }
}
