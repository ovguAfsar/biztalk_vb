using MappingStudio.Api.Models;

namespace MappingStudio.Api.Repositories;

public interface IUserRepository
{
    Task<UserDocument?> GetByUsernameAsync(
        string username,
        CancellationToken cancellationToken);

    Task CreateAsync(
        UserDocument user,
        CancellationToken cancellationToken);
}
