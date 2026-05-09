namespace AuthTemplate.Api.Models;

public sealed record AppUser(
    Guid Id,
    string FirebaseUid,
    string Email,
    string? DisplayName,
    string? PhotoUrl,
    string Provider,
    DateTime CreatedAt,
    DateTime LastLoginAt);
