namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Library katmanlarına göre ayrıştırılmış sabit genişlikli dosyayı temsil eder.
/// Inline-envelope biçiminde her fiziksel satır bir header/data/footer kaydı üretir.
/// </summary>
public sealed class FixedWidthParseResult
{
    public required string LibraryId { get; init; }

    public required string PatternType { get; init; }

    public required string Variant { get; init; }

    public string? InstitutionCode { get; init; }

    public required IReadOnlyList<IReadOnlyDictionary<string, string>>
        HeaderRecords { get; init; }

    public required IReadOnlyList<IReadOnlyDictionary<string, string>>
        DataRecords { get; init; }

    public required IReadOnlyList<IReadOnlyDictionary<string, string>>
        FooterRecords { get; init; }
}
