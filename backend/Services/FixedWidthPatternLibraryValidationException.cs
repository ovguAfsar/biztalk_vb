namespace MappingStudio.Api.Services;

/// <summary>
/// Bir Library kaydı yapısal veya fiziksel yerleşim kurallarını ihlal ettiğinde oluşur.
/// </summary>
public sealed class FixedWidthPatternLibraryValidationException : Exception
{
    public FixedWidthPatternLibraryValidationException(IEnumerable<string> errors)
        : base("Fixed-width pattern library validation failed.")
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<string> Errors { get; }
}
