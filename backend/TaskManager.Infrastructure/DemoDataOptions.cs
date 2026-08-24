namespace TaskManager.Infrastructure;

/// <summary>Contains development-only demo seed settings.</summary>
public sealed class DemoDataOptions
{
    /// <summary>Gets or sets whether demo seeding is enabled.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the demo user's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the demo user's email.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the demo user's plaintext input password used only to create its hash.</summary>
    public string Password { get; set; } = string.Empty;
}
