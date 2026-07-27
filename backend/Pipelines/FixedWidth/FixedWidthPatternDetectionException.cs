namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Ham dosya için tek ve kesin bir aktif Library deseni belirlenemediğinde oluşur.
/// </summary>
public sealed class FixedWidthPatternDetectionException : Exception
{
    public FixedWidthPatternDetectionException(IEnumerable<string> errors)
        : base("Fixed-width pattern could not be detected.")
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<string> Errors { get; }
}
