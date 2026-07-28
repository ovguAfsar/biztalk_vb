namespace MappingStudio.Api.Pipelines.FixedWidth;

/// <summary>
/// Ham dosya için tek ve kesin bir aktif Library deseni belirlenemediğinde oluşur.
/// </summary>
public sealed class FixedWidthPatternDetectionException : Exception
{
    public FixedWidthPatternDetectionException(IEnumerable<string> errors)
        : base("Sabit genişlikli dosya deseni algılanamadı.")
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<string> Errors { get; }
}
