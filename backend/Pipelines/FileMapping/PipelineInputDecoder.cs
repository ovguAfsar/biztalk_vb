namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class PipelineInputDecoder : IPipelineInputDecoder
{
    private const string JsonContentType = "application/json";
    private const string TextContentType = "text/plain";
    private const string XlsxContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly Utf8PipelineInputDecoder _utf8Decoder;
    private readonly XlsxPipelineInputDecoder _xlsxDecoder;

    public PipelineInputDecoder(
        Utf8PipelineInputDecoder utf8Decoder,
        XlsxPipelineInputDecoder xlsxDecoder)
    {
        _utf8Decoder = utf8Decoder;
        _xlsxDecoder = xlsxDecoder;
    }

    public DecodedPipelineInput Decode(PipelineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        PipelineInputMetadata.EnsureAllowedSize(
            input.Content.LongLength,
            input.FileName);

        return ResolveFormat(input) switch
        {
            PipelineInputFormat.Json =>
                _utf8Decoder.Decode(input, PipelineInputFormat.Json),
            PipelineInputFormat.Text =>
                _utf8Decoder.Decode(input, PipelineInputFormat.Text),
            PipelineInputFormat.Xlsx => _xlsxDecoder.Decode(input),
            _ => throw new InvalidOperationException(
                "Desteklenmeyen pipeline girdi formatı.")
        };
    }

    private static PipelineInputFormat ResolveFormat(PipelineInput input)
    {
        string extension = Path.GetExtension(input.FileName);

        if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            return PipelineInputFormat.Json;
        }

        if (extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            return PipelineInputFormat.Text;
        }

        if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return PipelineInputFormat.Xlsx;
        }

        string contentType = input.ContentType?
            .Split(';', 2)[0]
            .Trim() ?? string.Empty;

        return contentType.ToLowerInvariant() switch
        {
            JsonContentType => PipelineInputFormat.Json,
            TextContentType => PipelineInputFormat.Text,
            XlsxContentType => PipelineInputFormat.Xlsx,
            _ => throw new NotSupportedException(
                $"Desteklenmeyen dosya türü: '{input.FileName}'.")
        };
    }
}
