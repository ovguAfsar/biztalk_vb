using MappingStudio.Api.Models;

namespace MappingStudio.Api.DTOs;

/// <summary>
/// Admin tarafından yeni bir sabit genişlikli Library sürümü oluşturmak için gönderilir.
/// Fiziksel alan başlangıç pozisyonlarının tamamı 1-based olmalıdır.
/// </summary>
public sealed class CreateFixedWidthPatternLibraryRequest
{
    public string? PatternType { get; init; }

    public string? Variant { get; init; }

    public string? DisplayName { get; init; }

    public int Version { get; init; }

    public bool IsActive { get; init; }

    public string? PositionUnit { get; init; }

    public string? Encoding { get; init; }

    public string? LineEnding { get; init; }

    public string? LayoutMode { get; init; }

    public FixedWidthPatternLayersDocument? Layers { get; init; }

    public FixedWidthFieldLocatorDocument? InstitutionCodeLocator { get; init; }
}
