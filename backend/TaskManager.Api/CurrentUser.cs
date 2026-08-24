using System.Security.Claims;

namespace TaskManager.Api;

/// <summary>Provides identity information for the authenticated request.</summary>
public interface ICurrentUser
{
    /// <summary>Gets the authenticated user's stable identifier.</summary>
    Guid UserId { get; }
}

/// <summary>Reads the current user identifier from trusted authentication claims.</summary>
/// <param name="accessor">The current HTTP context accessor.</param>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    /// <inheritdoc />
    public Guid UserId
    {
        get
        {
            var userId = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException("The authenticated user has no name identifier claim.");
            }

            if (!Guid.TryParse(userId, out var parsedUserId))
            {
                throw new UnauthorizedAccessException("The user identifier claim is invalid.");
            }

            return parsedUserId;
        }
    }
}
