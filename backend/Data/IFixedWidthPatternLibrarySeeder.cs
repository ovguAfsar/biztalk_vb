namespace MappingStudio.Api.Data;

/// <summary>
/// Kodda bulunan eski desen tanımlarını MongoDB Library'ye bir defa taşır.
/// </summary>
public interface IFixedWidthPatternLibrarySeeder
{
    Task<FixedWidthPatternLibrarySeedResult> SeedDefaultsAsync(
        CancellationToken cancellationToken);
}

public sealed record FixedWidthPatternLibrarySeedResult(
    int Total,
    int Created,
    int Skipped,
    IReadOnlyList<string> CreatedLibraries,
    IReadOnlyList<string> SkippedLibraries);
