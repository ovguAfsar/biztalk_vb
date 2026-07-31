using System.ComponentModel.DataAnnotations;

namespace MappingStudio.Api.Options;

public sealed class FtpOptions
{
    public const string SectionName = "Ftp";

    [Required]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 21;

    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string RemotePath { get; init; } = string.Empty;

    public string RemoteDirectory { get; init; } = "/";

    public string FilePattern { get; init; } = "*";

    public bool UseSsl { get; init; } = false;
}
