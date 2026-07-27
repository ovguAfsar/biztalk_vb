using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MappingStudio.Api.Models;

// Sabit genişlikli bir dosya deseninin merkezi Library tanımıdır.
// Pattern, varyant, sürüm, katmanlar ve fiziksel alan yerleşimleri burada tutulur.
[BsonIgnoreExtraElements]
public sealed class FixedWidthPatternLibraryDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public required string Id { get; init; }

    [BsonElement("patternType")]
    public required string PatternType { get; init; }

    // Aynı pattern'in farklı fiziksel biçimlerini ayırır.
    // Örnek: TÖS için line-511 ve aad-519.
    [BsonElement("variant")]
    public required string Variant { get; init; }

    [BsonElement("displayName")]
    public required string DisplayName { get; init; }

    [BsonElement("version")]
    public required int Version { get; init; }

    [BsonElement("isActive")]
    public required bool IsActive { get; init; }

    // Şimdilik "character" kullanılacak.
    // İleride byte tabanlı pozisyonlara geçiş için modelde tutulur.
    [BsonElement("positionUnit")]
    public required string PositionUnit { get; init; }

    [BsonElement("encoding")]
    public required string Encoding { get; init; }

    [BsonElement("lineEnding")]
    public required string LineEnding { get; init; }

    // Katmanların dosyada ayrı satırlarda mı, yalnızca data satırları olarak mı
    // veya tek fiziksel satır içinde art arda mı bulunduğunu belirtir.
    [BsonElement("layoutMode")]
    public required string LayoutMode { get; init; }

    [BsonElement("layers")]
    public required FixedWidthPatternLayersDocument Layers { get; init; }

    // Kurum kodunun hangi katman ve alandan okunacağını belirtir.
    // Header içermeyen desenlerde null olabilir.
    [BsonElement("institutionCodeLocator")]
    public FixedWidthFieldLocatorDocument? InstitutionCodeLocator { get; init; }

    [BsonElement("createdAt")]
    public required DateTime CreatedAt { get; init; }

    [BsonElement("updatedAt")]
    public required DateTime UpdatedAt { get; init; }
}

// Bir desenin header, data ve footer katmanlarını bir arada tutar.
// Data zorunludur; header ve footer her desende bulunmayabilir.
[BsonIgnoreExtraElements]
public sealed class FixedWidthPatternLayersDocument
{
    [BsonElement("header")]
    public FixedWidthLayerDocument? Header { get; init; }

    [BsonElement("data")]
    public required FixedWidthLayerDocument Data { get; init; }

    [BsonElement("footer")]
    public FixedWidthLayerDocument? Footer { get; init; }
}

// Bir katmanın satır uzunluğunu, tekrar sınırlarını ve fiziksel alanlarını tanımlar.
[BsonIgnoreExtraElements]
public sealed class FixedWidthLayerDocument
{
    [BsonElement("length")]
    public required int Length { get; init; }

    [BsonElement("minOccurrences")]
    public required int MinOccurrences { get; init; }

    // Null, katmanın üst tekrar sınırı olmadığı anlamına gelir.
    // Örneğin data katmanı bir veya daha fazla satır içerebilir.
    [BsonElement("maxOccurrences")]
    public int? MaxOccurrences { get; init; }

    [BsonElement("fields")]
    public required List<FixedWidthFieldDocument> Fields { get; init; }
}

// Sabit genişlikli satır içindeki tek bir fiziksel alanı tanımlar.
// Library içindeki bütün StartPosition değerleri 1-based tutulur.
[BsonIgnoreExtraElements]
public sealed class FixedWidthFieldDocument
{
    [BsonElement("name")]
    public required string Name { get; init; }

    [BsonElement("displayName")]
    public string? DisplayName { get; init; }

    [BsonElement("startPosition")]
    public required int StartPosition { get; init; }

    [BsonElement("length")]
    public required int Length { get; init; }

    [BsonElement("type")]
    public required string Type { get; init; }

    [BsonElement("required")]
    public required bool Required { get; init; }

    [BsonElement("align")]
    public string? Align { get; init; }

    [BsonElement("padChar")]
    public string? PadChar { get; init; }

    [BsonElement("trimMode")]
    public string? TrimMode { get; init; }

    [BsonElement("format")]
    public string? Format { get; init; }

    [BsonElement("fixedValue")]
    public string? FixedValue { get; init; }

    // TÖS data kayıt tipindeki D/I gibi birden fazla geçerli fiziksel
    // değerin tanımlanmasına izin verir.
    [BsonElement("allowedValues")]
    public List<string>? AllowedValues { get; init; }

    // H, F gibi sabit değerlerin desen/katman tanımada kullanılacağını belirtir.
    [BsonElement("isDiscriminator")]
    public bool IsDiscriminator { get; init; }

    // EndPosition MongoDB'ye yazılmaz; 1-based başlangıç ve uzunluktan hesaplanır.
    [BsonIgnore]
    public int EndPosition => StartPosition + Length - 1;
}

// Kurum kodu gibi özel bir alanın hangi katmanda bulunduğunu gösterir.
[BsonIgnoreExtraElements]
public sealed class FixedWidthFieldLocatorDocument
{
    [BsonElement("layer")]
    public required string Layer { get; init; }

    [BsonElement("fieldName")]
    public required string FieldName { get; init; }
}
