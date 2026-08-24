namespace TaskManager.Infrastructure;

/// <summary>Contains JWT signing and validation settings.</summary>
public sealed class JwtOptions
{
    /// <summary>Gets or sets the token issuer.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>Gets or sets the token audience.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Gets or sets the symmetric signing key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets the access-token lifetime in minutes.</summary>
    public int ExpirationMinutes { get; set; } = 60;
}
