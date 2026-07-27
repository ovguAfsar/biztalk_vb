using MappingStudio.Api.Models;
using MappingStudio.Api.Options;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MappingStudio.Api.Repositories;

/// <summary>
/// Sabit genişlikli desen Library kayıtlarının MongoDB işlemlerini gerçekleştirir.
/// </summary>
public sealed class FixedWidthPatternLibraryRepository : IFixedWidthPatternLibraryRepository
{
    private readonly IMongoCollection<FixedWidthPatternLibraryDocument> _libraries;

    public FixedWidthPatternLibraryRepository(
        IMongoDatabase database,
        IOptions<MongoDbOptions> options)
    {
        _libraries = database.GetCollection<FixedWidthPatternLibraryDocument>(
            options.Value.FixedWidthPatternLibrariesCollectionName);

        CreateIndexes();
    }

    public Task CreateAsync(
        FixedWidthPatternLibraryDocument library,
        CancellationToken cancellationToken)
    {
        return _libraries.InsertOneAsync(
            library,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await _libraries
            .Find(Builders<FixedWidthPatternLibraryDocument>.Filter.Empty)
            .SortBy(library => library.PatternType)
            .ThenBy(library => library.Variant)
            .ThenByDescending(library => library.Version)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> GetAllActiveAsync(
        CancellationToken cancellationToken)
    {
        var filter = Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
            library => library.IsActive,
            true);

        return await _libraries
            .Find(filter)
            .SortBy(library => library.PatternType)
            .ThenBy(library => library.Variant)
            .ToListAsync(cancellationToken);
    }

    public async Task<FixedWidthPatternLibraryDocument?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var filter = Builders<FixedWidthPatternLibraryDocument>.Filter
            .Eq(library => library.Id, id);

        return await _libraries
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FixedWidthPatternLibraryDocument?> DeactivateAsync(
        string id,
        DateTime updatedAt,
        CancellationToken cancellationToken)
    {
        var filter = Builders<FixedWidthPatternLibraryDocument>.Filter.And(
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.Id,
                id),
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.IsActive,
                true));
        var update = Builders<FixedWidthPatternLibraryDocument>.Update
            .Set(library => library.IsActive, false)
            .Set(library => library.UpdatedAt, updatedAt);

        return await _libraries.FindOneAndUpdateAsync(
            filter,
            update,
            new FindOneAndUpdateOptions<FixedWidthPatternLibraryDocument>
            {
                ReturnDocument = ReturnDocument.After
            },
            cancellationToken);
    }

    public async Task<FixedWidthPatternLibraryDocument?> GetActiveAsync(
        string patternType,
        string variant,
        CancellationToken cancellationToken)
    {
        var filter = Builders<FixedWidthPatternLibraryDocument>.Filter.And(
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.PatternType,
                Normalize(patternType)),
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.Variant,
                Normalize(variant)),
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.IsActive,
                true));

        return await _libraries
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FixedWidthPatternLibraryDocument>> FindActiveByDataLengthAsync(
        int dataLength,
        CancellationToken cancellationToken)
    {
        var filter = Builders<FixedWidthPatternLibraryDocument>.Filter.And(
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.IsActive,
                true),
            Builders<FixedWidthPatternLibraryDocument>.Filter.Eq(
                library => library.Layers.Data.Length,
                dataLength));

        return await _libraries
            .Find(filter)
            .SortBy(library => library.PatternType)
            .ThenBy(library => library.Variant)
            .ToListAsync(cancellationToken);
    }

    private void CreateIndexes()
    {
        // Aynı desen ve varyant için yalnızca bir aktif sürüm bulunabilir.
        var activeLibraryFilter = Builders<FixedWidthPatternLibraryDocument>.Filter
            .Eq(library => library.IsActive, true);

        _libraries.Indexes.CreateOne(
            new CreateIndexModel<FixedWidthPatternLibraryDocument>(
                Builders<FixedWidthPatternLibraryDocument>.IndexKeys
                    .Ascending(library => library.PatternType)
                    .Ascending(library => library.Variant),
                new CreateIndexOptions<FixedWidthPatternLibraryDocument>
                {
                    Name = "ux_active_patternType_variant",
                    Unique = true,
                    PartialFilterExpression = activeLibraryFilter
                }));

        // Aynı desen sürüm numarasının geçmişte ikinci kez kullanılmasını engeller.
        _libraries.Indexes.CreateOne(
            new CreateIndexModel<FixedWidthPatternLibraryDocument>(
                Builders<FixedWidthPatternLibraryDocument>.IndexKeys
                    .Ascending(library => library.PatternType)
                    .Ascending(library => library.Variant)
                    .Ascending(library => library.Version),
                new CreateIndexOptions
                {
                    Name = "ux_patternType_variant_version",
                    Unique = true
                }));

        // Pipeline'ın satır uzunluğundan aktif desen adaylarını hızlı bulmasını sağlar.
        _libraries.Indexes.CreateOne(
            new CreateIndexModel<FixedWidthPatternLibraryDocument>(
                Builders<FixedWidthPatternLibraryDocument>.IndexKeys
                    .Ascending(library => library.Layers.Data.Length)
                    .Ascending(library => library.IsActive),
                new CreateIndexOptions
                {
                    Name = "idx_dataLength_isActive"
                }));
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToLowerInvariant();
    }
}
