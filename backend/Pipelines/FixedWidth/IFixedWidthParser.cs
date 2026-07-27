using MappingStudio.Api.Models;

namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Ham TXT içeriğini verilen merkezi Library tanımına göre alanlara ayırır.
/// </summary>
public interface IFixedWidthParser
{
    FixedWidthParseResult Parse(
        string rawData,
        FixedWidthPatternLibraryDocument library);
}
