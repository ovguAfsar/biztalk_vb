using System.Text;
using System.Text.Json;
using FluentFTP;
using MappingStudio.Api.Options;
using Microsoft.Extensions.Options;

namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class FtpSenderAdapter : ISenderAdapter
{
    private readonly FtpOptions _options;

    public FtpSenderAdapter(IOptions<FtpOptions> options)
    {
        _options = options.Value;
    }

    public Task SendAsync(
        object output,
        CancellationToken cancellationToken) =>
        SendAsync("output", output, cancellationToken);

    public async Task SendAsync(
        string sourceFileName,
        object output,
        CancellationToken cancellationToken)
    {
        var (content, extension) = SerializeOutput(output);
        var safeName = Path.GetFileNameWithoutExtension(
            Path.GetFileName(sourceFileName));
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "output";
        }

        var remotePath = CombineRemotePath(
            _options.RemoteDirectory,
            $"{safeName}.output.{extension}");

        using var client = new AsyncFtpClient(
            _options.Host,
            _options.Username,
            _options.Password,
            _options.Port);
        client.Config.EncryptionMode = _options.UseSsl
            ? FtpEncryptionMode.Explicit
            : FtpEncryptionMode.None;

        await client.Connect(cancellationToken);
        var status = await client.UploadBytes(
            content,
            remotePath,
            FtpRemoteExists.Overwrite,
            createRemoteDir: true,
            progress: null,
            cancellationToken);

        if (status != FtpStatus.Success)
        {
            throw new IOException(
                $"Çıktı FTP sunucusuna gönderilemedi: {remotePath}");
        }
    }

    private static (byte[] Content, string Extension) SerializeOutput(
        object output)
    {
        if (TryGetFileContent(output, out var fileContent))
        {
            return (
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
                    .GetBytes(fileContent),
                "txt");
        }

        return (
            JsonSerializer.SerializeToUtf8Bytes(
                output,
                output.GetType(),
                new JsonSerializerOptions { WriteIndented = true }),
            "json");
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

    private static string CombineRemotePath(
        string directory,
        string fileName)
    {
        var normalizedDirectory = string.IsNullOrWhiteSpace(directory)
            ? "/"
            : "/" + directory.Trim().Trim('/');
        return normalizedDirectory == "/"
            ? $"/{fileName}"
            : $"{normalizedDirectory}/{fileName}";
    }
}
