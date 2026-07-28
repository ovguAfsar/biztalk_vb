using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MappingStudio.Api.Models;

[BsonIgnoreExtraElements]
public sealed class UserDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public required string Id { get; init; }

    [BsonElement("username")]
    public required string Username { get; init; }

    [BsonElement("displayName")]
    public required string DisplayName { get; init; }

    [BsonElement("role")]
    public required string Role { get; init; }

    [BsonElement("passwordHash")]
    public required string PasswordHash { get; init; }

    [BsonElement("isActive")]
    public bool IsActive { get; init; } = true;

    [BsonElement("createdAt")]
    public required DateTime CreatedAt { get; init; }

    [BsonElement("updatedAt")]
    public required DateTime UpdatedAt { get; init; }
}
