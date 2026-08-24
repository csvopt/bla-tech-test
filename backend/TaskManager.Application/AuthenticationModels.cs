namespace TaskManager.Application;

/// <summary>Contains values used to register a user.</summary>
public sealed record RegisterRequest(string? Name, string? Email, string? Password);

/// <summary>Contains credentials used to authenticate a user.</summary>
public sealed record LoginRequest(string? Email, string? Password);

/// <summary>Represents user data safe to return to clients.</summary>
public sealed record UserResponse(Guid Id, string Name, string Email);

/// <summary>Represents a signed access token and its expiration.</summary>
public sealed record AccessToken(string Token, DateTimeOffset ExpiresAtUtc);
