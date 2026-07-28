using MappingStudio.Api.DTOs;
using MappingStudio.Api.Models;
using MappingStudio.Api.Repositories;
using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;

namespace MappingStudio.Api.Services;

public sealed class AuthService : IAuthService
{
    private static readonly DefaultUser[] DefaultUsers =
    [
        new(
            Username: "admin",
            Password: "admin123",
            DisplayName: "Admin Kullanıcı",
            Role: "admin"),
        new(
            Username: "kullanici",
            Password: "kullanici123",
            DisplayName: "Normal Kullanıcı",
            Role: "user")
    ];

    private readonly IUserRepository _users;
    private readonly IPasswordHasher<UserDocument> _passwordHasher;

    public AuthService(
        IUserRepository users,
        IPasswordHasher<UserDocument> passwordHasher)
    {
        _users = users;
        _passwordHasher = passwordHasher;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetByUsernameAsync(
            request.Username ?? string.Empty,
            cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password ?? string.Empty);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return new LoginResponse
        {
            Username = user.Username,
            DisplayName = user.DisplayName,
            Role = user.Role
        };
    }

    public async Task SeedDefaultUsersAsync(CancellationToken cancellationToken)
    {
        foreach (var defaultUser in DefaultUsers)
        {
            var existingUser = await _users.GetByUsernameAsync(
                defaultUser.Username,
                cancellationToken);

            if (existingUser is not null)
            {
                continue;
            }

            var now = DateTime.UtcNow;
            var user = new UserDocument
            {
                Id = ObjectId.GenerateNewId().ToString(),
                Username = UserRepository.NormalizeUsername(defaultUser.Username),
                DisplayName = defaultUser.DisplayName,
                Role = defaultUser.Role,
                PasswordHash = string.Empty,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };

            var userWithPassword = new UserDocument
            {
                Id = user.Id,
                Username = user.Username,
                DisplayName = user.DisplayName,
                Role = user.Role,
                PasswordHash = _passwordHasher.HashPassword(user, defaultUser.Password),
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };

            await _users.CreateAsync(userWithPassword, cancellationToken);
        }
    }

    private sealed record DefaultUser(
        string Username,
        string Password,
        string DisplayName,
        string Role);
}
