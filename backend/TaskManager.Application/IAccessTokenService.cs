using TaskManager.Domain;

namespace TaskManager.Application;

/// <summary>Creates signed access tokens for authenticated users.</summary>
public interface IAccessTokenService
{
    /// <summary>Creates a signed access token for a user.</summary>
    AccessToken Create(User user);
}
