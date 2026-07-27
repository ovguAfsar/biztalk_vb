using MappingStudio.Api.DTOs;
using MappingStudio.Api.Models;
using MappingStudio.Api.Services;

namespace MappingStudio.Api.Data;

/// <summary>
/// Mevcut Maaş, MTV ve TÖS desenlerini idempotent biçimde MongoDB'ye taşır.
/// Runtime parser bu sınıftan değil, MongoDB Library kayıtlarından beslenecektir.
/// </summary>
public sealed class FixedWidthPatternLibrarySeeder
    : IFixedWidthPatternLibrarySeeder
{
    private readonly IFixedWidthPatternLibraryService _libraryService;

    public FixedWidthPatternLibrarySeeder(
        IFixedWidthPatternLibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    public async Task<FixedWidthPatternLibrarySeedResult> SeedDefaultsAsync(
        CancellationToken cancellationToken)
    {
        var defaults = new[]
        {
            FixedWidthPatternLibraryDefaults.CreateMaas(),
            FixedWidthPatternLibraryDefaults.CreateMtv(),
            FixedWidthPatternLibraryDefaults.CreateTos511(),
            FixedWidthPatternLibraryDefaults.CreateTos519()
        };

        var created = new List<string>();
        var skipped = new List<string>();

        foreach (var library in defaults)
        {
            var existing = await _libraryService.GetActiveAsync(
                library.PatternType,
                library.Variant,
                cancellationToken);

            var libraryKey = $"{library.PatternType}/{library.Variant}";
            if (existing is not null)
            {
                skipped.Add(libraryKey);
                continue;
            }

            await _libraryService.CreateAsync(
                ToCreateRequest(library),
                cancellationToken);

            created.Add(libraryKey);
        }

        return new FixedWidthPatternLibrarySeedResult(
            Total: defaults.Length,
            Created: created.Count,
            Skipped: skipped.Count,
            CreatedLibraries: created,
            SkippedLibraries: skipped);
    }

    private static CreateFixedWidthPatternLibraryRequest ToCreateRequest(
        FixedWidthPatternLibraryDocument library)
    {
        return new CreateFixedWidthPatternLibraryRequest
        {
            PatternType = library.PatternType,
            Variant = library.Variant,
            DisplayName = library.DisplayName,
            Version = library.Version,
            IsActive = library.IsActive,
            PositionUnit = library.PositionUnit,
            Encoding = library.Encoding,
            LineEnding = library.LineEnding,
            LayoutMode = library.LayoutMode,
            Layers = library.Layers,
            InstitutionCodeLocator = library.InstitutionCodeLocator
        };
    }
}
