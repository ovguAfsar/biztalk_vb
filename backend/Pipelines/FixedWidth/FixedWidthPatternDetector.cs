using MappingStudio.Api.Models;
using MappingStudio.Api.Services;

namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Fiziksel satır uzunluklarıyla adayları daraltır, kesin kararı parser
/// doğrulamasına bırakır. Kullanıcıdan pattern veya kurum seçimi istemez.
/// </summary>
public sealed class FixedWidthPatternDetector : IFixedWidthPatternDetector
{
    private readonly IFixedWidthPatternLibraryService _libraryService;
    private readonly IFixedWidthParser _parser;

    public FixedWidthPatternDetector(
        IFixedWidthPatternLibraryService libraryService,
        IFixedWidthParser parser)
    {
        _libraryService = libraryService;
        _parser = parser;
    }

    public async Task<FixedWidthParseResult> DetectAndParseAsync(
        string rawData,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawData))
        {
            throw new FixedWidthPatternDetectionException(
                ["Girdi dosyası boş."]);
        }

        var libraries = await _libraryService.GetAllActiveAsync(
            cancellationToken);
        var lines = GetPhysicalLines(rawData);
        var candidates = libraries
            .Where(library => MatchesPhysicalShape(lines, library))
            .ToList();

        if (candidates.Count == 0)
        {
            throw new FixedWidthPatternDetectionException(
                [
                    "Girdinin fiziksel satır uzunluklarıyla eşleşen aktif "
                    + $"bir kütüphane deseni bulunamadı: {DescribeLineLengths(lines)}."
                ]);
        }

        var matches = new List<FixedWidthParseResult>();
        var candidateErrors = new List<string>();

        foreach (var candidate in candidates)
        {
            try
            {
                matches.Add(_parser.Parse(rawData, candidate));
            }
            catch (FixedWidthParseException exception)
            {
                var key = $"{candidate.PatternType}/{candidate.Variant}";
                candidateErrors.Add(
                    $"{key}: {string.Join(" | ", exception.Errors)}");
            }
        }

        if (matches.Count == 1)
        {
            return matches[0];
        }

        if (matches.Count > 1)
        {
            var matchingPatterns = matches.Select(
                match => $"{match.PatternType}/{match.Variant}");

            throw new FixedWidthPatternDetectionException(
                [
                    "Girdi birden fazla aktif kütüphane deseniyle eşleşiyor: "
                    + string.Join(", ", matchingPatterns) + "."
                ]);
        }

        throw new FixedWidthPatternDetectionException(
            [
                "Fiziksel yapı kütüphane adaylarıyla eşleşti ancak alan "
                + "doğrulaması başarısız oldu.",
                .. candidateErrors
            ]);
    }

    private static IReadOnlyList<string> GetPhysicalLines(string rawData)
    {
        var normalized = rawData
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        var lines = normalized.Split('\n').ToList();

        if (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }

    private static bool MatchesPhysicalShape(
        IReadOnlyList<string> lines,
        FixedWidthPatternLibraryDocument library)
    {
        if (lines.Count == 0)
        {
            return false;
        }

        return library.LayoutMode.Trim().ToLowerInvariant() switch
        {
            "data-only" => lines.All(
                line => line.Length == library.Layers.Data.Length),

            "separate-lines" => MatchesSeparateLines(lines, library.Layers),

            "inline-envelope" => MatchesInlineEnvelope(lines, library.Layers),

            _ => false
        };
    }

    private static bool MatchesSeparateLines(
        IReadOnlyList<string> lines,
        FixedWidthPatternLayersDocument layers)
    {
        var headerCount = layers.Header is null ? 0 : 1;
        var footerCount = layers.Footer is null ? 0 : 1;
        var dataCount = lines.Count - headerCount - footerCount;

        if (dataCount < layers.Data.MinOccurrences)
        {
            return false;
        }

        if (layers.Data.MaxOccurrences.HasValue
            && dataCount > layers.Data.MaxOccurrences.Value)
        {
            return false;
        }

        if (layers.Header is not null
            && lines[0].Length != layers.Header.Length)
        {
            return false;
        }

        if (layers.Footer is not null
            && lines[^1].Length != layers.Footer.Length)
        {
            return false;
        }

        return lines
            .Skip(headerCount)
            .Take(dataCount)
            .All(line => line.Length == layers.Data.Length);
    }

    private static bool MatchesInlineEnvelope(
        IReadOnlyList<string> lines,
        FixedWidthPatternLayersDocument layers)
    {
        if (layers.Header is null || layers.Footer is null)
        {
            return false;
        }

        if (lines.Count < layers.Data.MinOccurrences)
        {
            return false;
        }

        var expectedLength =
            layers.Header.Length + layers.Data.Length + layers.Footer.Length;

        return lines.All(line => line.Length == expectedLength);
    }

    private static string DescribeLineLengths(IReadOnlyList<string> lines)
    {
        return string.Join(
            ", ",
            lines.Select((line, index) => $"{index + 1}:{line.Length}"));
    }
}
