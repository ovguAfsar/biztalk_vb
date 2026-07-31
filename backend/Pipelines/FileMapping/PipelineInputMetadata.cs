namespace MappingStudio.Api.Pipelines.FileMapping;

public static class PipelineInputMetadata
{
    public const int MaximumContentLength = 10 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> ContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".json"] = "application/json",
            [".txt"] = "text/plain",
            [".xlsx"] =
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

    public static bool IsSupported(string fileName) =>
        ContentTypes.ContainsKey(Path.GetExtension(fileName));

    public static string? GetContentType(string fileName) =>
        ContentTypes.TryGetValue(
            Path.GetExtension(fileName),
            out string? contentType)
            ? contentType
            : null;

    public static void EnsureAllowedSize(long length, string fileName)
    {
        if (length > MaximumContentLength)
        {
            throw new InvalidDataException(
                $"'{fileName}' dosyası 10 MB sınırını aşıyor.");
        }
    }
}
