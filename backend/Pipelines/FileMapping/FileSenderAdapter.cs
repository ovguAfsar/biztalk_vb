using System.Text;
using System.Text.Json;
using MappingStudio.Api.Options;
using Microsoft.Extensions.Options;

namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class FileSenderAdapter : ISenderAdapter
{
    private readonly string _outputFilePath;

    public FileSenderAdapter(
        IOptions<FilePipelineOptions> options,
        IHostEnvironment environment)
    {
        _outputFilePath = Path.GetFullPath(
            options.Value.OutputFilePath,
            environment.ContentRootPath);
    }

    public async Task SendAsync(
        object output,
        CancellationToken cancellationToken)
    {
        if (TryGetFileContent(output, out var fileContent))
        {
            var textOutputPath = Path.ChangeExtension(
                _outputFilePath,
                ".txt");
            await WriteTextAsync(
                textOutputPath,
                fileContent,
                cancellationToken);
            return;
        }

        await WriteJsonAsync(_outputFilePath, output, cancellationToken);
    }

    public async Task SendAsync(
        string sourceFileName,
        object output,
        CancellationToken cancellationToken)
    {
        string outputDirectory = Path.GetDirectoryName(_outputFilePath)
            ?? throw new InvalidOperationException(
                "Pipeline output directory could not be resolved.");

        string safeFileName = Path.GetFileNameWithoutExtension(
            Path.GetFileName(sourceFileName));

        if (TryGetFileContent(output, out var fileContent))
        {
            await WriteTextAsync(
                Path.Combine(outputDirectory, $"{safeFileName}.output.txt"),
                fileContent,
                cancellationToken);
            return;
        }

        await WriteJsonAsync(
            Path.Combine(outputDirectory, $"{safeFileName}.output.json"),
            output,
            cancellationToken);
    }

    private static async Task WriteJsonAsync(
        string outputFilePath,
        object output,
        CancellationToken cancellationToken)
    {
        string? outputDirectory = Path.GetDirectoryName(outputFilePath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        await using FileStream stream = File.Create(outputFilePath);

        await JsonSerializer.SerializeAsync(
            stream,
            output,
            output.GetType(),
            new JsonSerializerOptions
            {
                WriteIndented = true
            },
            cancellationToken);
    }

    private static async Task WriteTextAsync(
        string outputFilePath,
        string content,
        CancellationToken cancellationToken)
    {
        EnsureOutputDirectory(outputFilePath);
        await File.WriteAllTextAsync(
            outputFilePath,
            content,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            cancellationToken);
    }

    private static bool TryGetFileContent(
        object output,
        out string fileContent)
    {
        if (output is IReadOnlyDictionary<string, object?> readOnly
            && readOnly.TryGetValue("fileContent", out var readOnlyValue)
            && readOnlyValue is not null)
        {
            fileContent = readOnlyValue.ToString() ?? string.Empty;
            return true;
        }

        if (output is IDictionary<string, object?> dictionary
            && dictionary.TryGetValue("fileContent", out var value)
            && value is not null)
        {
            fileContent = value.ToString() ?? string.Empty;
            return true;
        }

        if (output is JsonElement element
            && element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty("fileContent", out var property)
            && property.ValueKind == JsonValueKind.String)
        {
            fileContent = property.GetString() ?? string.Empty;
            return true;
        }

        fileContent = string.Empty;
        return false;
    }

    private static void EnsureOutputDirectory(string outputFilePath)
    {
        string? outputDirectory = Path.GetDirectoryName(outputFilePath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }
    }
}
