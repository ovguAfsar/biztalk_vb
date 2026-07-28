using MappingStudio.Api.DTOs;

namespace MappingStudio.Api.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken);

    Task SeedDefaultUsersAsync(CancellationToken cancellationToken);
}
