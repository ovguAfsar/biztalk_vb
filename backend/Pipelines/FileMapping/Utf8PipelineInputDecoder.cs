using System.Text;
using System.Text.Json;

namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class Utf8PipelineInputDecoder
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public DecodedPipelineInput Decode(
        PipelineInput input,
        PipelineInputFormat format)
    {
        string rawData = StrictUtf8
            .GetString(input.Content)
            .TrimStart('\uFEFF');

        if (format == PipelineInputFormat.Json)
        {
            using JsonDocument document = JsonDocument.Parse(rawData);
            if (document.RootElement.ValueKind is not (
                JsonValueKind.Object or JsonValueKind.Array))
            {
                throw new JsonException(
                    "JSON girdisinin kökü nesne veya dizi olmalıdır.");
            }
        }

        return new DecodedPipelineInput(
            input.FileName,
            format,
            rawData);
    }
}
