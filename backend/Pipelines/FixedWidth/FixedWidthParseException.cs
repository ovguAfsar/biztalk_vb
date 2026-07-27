namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Ham dosyanın seçilen Library fiziksel yapısına uymadığını bildirir.
/// </summary>
public sealed class FixedWidthParseException : Exception
{
    public FixedWidthParseException(IEnumerable<string> errors)
        : base("Fixed-width input could not be parsed.")
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<string> Errors { get; }
}
