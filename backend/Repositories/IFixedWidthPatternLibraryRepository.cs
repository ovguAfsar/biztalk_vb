using MappingStudio.Api.Models;

namespace MappingStudio.Api.Repositories;

/// <summary>
/// Sabit genişlikli desen Library kayıtlarının veritabanı işlemlerini tanımlar.
/// </summary>
public interface IFixedWidthPatternLibraryRepository
{
    Task CreateAsync(
        FixedWidthPatternLibraryDocument library,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> GetAllAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> GetAllActiveAsync(
        CancellationToken cancellationToken);

    Task<FixedWidthPatternLibraryDocument?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken);

    Task<FixedWidthPatternLibraryDocument?> DeactivateAsync(
        string id,
        DateTime updatedAt,
        CancellationToken cancellationToken);

    Task<FixedWidthPatternLibraryDocument?> GetActiveAsync(
        string patternType,
        string variant,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> FindActiveByDataLengthAsync(
        int dataLength,
        CancellationToken cancellationToken);
}
