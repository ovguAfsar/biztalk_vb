using MappingStudio.Api.DTOs;
using MappingStudio.Api.Models;

namespace MappingStudio.Api.Services;

/// <summary>
/// Library kayıtlarının doğrulama ve erişim akışını yönetir.
/// </summary>
public interface IFixedWidthPatternLibraryService
{
    Task<FixedWidthPatternLibraryDocument> CreateAsync(
        CreateFixedWidthPatternLibraryRequest? request,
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
        CancellationToken cancellationToken);

    Task<FixedWidthPatternLibraryDocument?> GetActiveAsync(
        string patternType,
        string variant,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> FindActiveByDataLengthAsync(
        int dataLength,
        CancellationToken cancellationToken);
}
