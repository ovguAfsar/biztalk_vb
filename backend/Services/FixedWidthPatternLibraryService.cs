using MappingStudio.Api.DTOs;
using MappingStudio.Api.Models;
using MappingStudio.Api.Repositories;
using MongoDB.Bson;

namespace MappingStudio.Api.Services;

/// <summary>
/// Library kayıtlarını doğrular ve kalıcı veri işlemlerini repository üzerinden yürütür.
/// </summary>
public sealed class FixedWidthPatternLibraryService : IFixedWidthPatternLibraryService
{
    private readonly IFixedWidthPatternLibraryRepository _repository;
    private readonly IFixedWidthPatternLibraryValidator _validator;

    public FixedWidthPatternLibraryService(
        IFixedWidthPatternLibraryRepository repository,
        IFixedWidthPatternLibraryValidator validator)
    {
        _repository = repository;
        _validator = validator;
    }

    public async Task<FixedWidthPatternLibraryDocument> CreateAsync(
        CreateFixedWidthPatternLibraryRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new FixedWidthPatternLibraryValidationException(
                ["Request body is required."]);
        }

        var now = DateTime.UtcNow;
        var library = new FixedWidthPatternLibraryDocument
        {
            Id = ObjectId.GenerateNewId().ToString(),
            PatternType = request.PatternType?.Trim().ToLowerInvariant()
                ?? string.Empty,
            Variant = request.Variant?.Trim().ToLowerInvariant()
                ?? string.Empty,
            DisplayName = request.DisplayName?.Trim() ?? string.Empty,
            Version = request.Version,
            IsActive = request.IsActive,
            PositionUnit = request.PositionUnit?.Trim().ToLowerInvariant()
                ?? string.Empty,
            Encoding = request.Encoding?.Trim().ToLowerInvariant()
                ?? string.Empty,
            LineEnding = request.LineEnding?.Trim().ToLowerInvariant()
                ?? string.Empty,
            LayoutMode = request.LayoutMode?.Trim().ToLowerInvariant()
                ?? string.Empty,
            Layers = request.Layers ?? new FixedWidthPatternLayersDocument
            {
                Data = new FixedWidthLayerDocument
                {
                    Length = 0,
                    MinOccurrences = 0,
                    Fields = []
                }
            },
            InstitutionCodeLocator = request.InstitutionCodeLocator,
            CreatedAt = now,
            UpdatedAt = now
        };

        var errors = _validator.Validate(library);
        if (errors.Count > 0)
        {
            throw new FixedWidthPatternLibraryValidationException(errors);
        }

        await _repository.CreateAsync(library, cancellationToken);
        return library;
    }

    public Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return _repository.GetAllAsync(cancellationToken);
    }

    public Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> GetAllActiveAsync(
        CancellationToken cancellationToken)
    {
        return _repository.GetAllActiveAsync(cancellationToken);
    }

    public Task<FixedWidthPatternLibraryDocument?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken)
    {
        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public Task<FixedWidthPatternLibraryDocument?> DeactivateAsync(
        string id,
        CancellationToken cancellationToken)
    {
        return _repository.DeactivateAsync(
            id,
            DateTime.UtcNow,
            cancellationToken);
    }

    public Task<FixedWidthPatternLibraryDocument?> GetActiveAsync(
        string patternType,
        string variant,
        CancellationToken cancellationToken)
    {
        return _repository.GetActiveAsync(
            patternType,
            variant,
            cancellationToken);
    }

    public Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> FindActiveByDataLengthAsync(
        int dataLength,
        CancellationToken cancellationToken)
    {
        return _repository.FindActiveByDataLengthAsync(
            dataLength,
            cancellationToken);
    }
}
