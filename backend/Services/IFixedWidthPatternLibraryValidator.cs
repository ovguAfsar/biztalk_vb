using MappingStudio.Api.Models;

namespace MappingStudio.Api.Services;

// Library kayıtlarını MongoDB'ye yazmadan önce yapısal ve
// fiziksel pozisyon kurallarına göre doğrular.
public interface IFixedWidthPatternLibraryValidator
{
    IReadOnlyList<string> Validate(
        FixedWidthPatternLibraryDocument library);
}