using MappingStudio.Api.Models;
using MappingStudio.Api.Options;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MappingStudio.Api.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IMongoCollection<UserDocument> _users;

    public UserRepository(
        IMongoDatabase database,
        IOptions<MongoDbOptions> options)
    {
        _users = database.GetCollection<UserDocument>(
            options.Value.UsersCollectionName);

        _users.Indexes.CreateOne(new CreateIndexModel<UserDocument>(
            Builders<UserDocument>.IndexKeys.Ascending(user => user.Username),
            new CreateIndexOptions
            {
                Name = "ux_username",
                Unique = true
            }));
    }

    public async Task<UserDocument?> GetByUsernameAsync(
        string username,
        CancellationToken cancellationToken)
    {
        var normalizedUsername = NormalizeUsername(username);
        var filter = Builders<UserDocument>.Filter.Eq(
            user => user.Username,
            normalizedUsername);

        return await _users
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task CreateAsync(
        UserDocument user,
        CancellationToken cancellationToken)
    {
        return _users.InsertOneAsync(
            user,
            cancellationToken: cancellationToken);
    }

    public static string NormalizeUsername(string username)
    {
        return username.Trim().ToLowerInvariant();
    }
}
