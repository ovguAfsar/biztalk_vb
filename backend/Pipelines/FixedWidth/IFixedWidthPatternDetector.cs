namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Ham dosyaya uyan tek aktif Library desenini otomatik bulur ve ayrıştırır.
/// </summary>
public interface IFixedWidthPatternDetector
{
    Task<FixedWidthParseResult> DetectAndParseAsync(
        string rawData,
        CancellationToken cancellationToken);
}
