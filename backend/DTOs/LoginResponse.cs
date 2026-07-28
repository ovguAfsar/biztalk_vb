namespace MappingStudio.Api.DTOs;

public sealed class LoginResponse
{
    public required string Username { get; init; }

    public required string DisplayName { get; init; }

    public required string Role { get; init; }
}
