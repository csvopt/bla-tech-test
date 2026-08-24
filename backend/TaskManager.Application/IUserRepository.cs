using TaskManager.Domain;

namespace TaskManager.Application;

/// <summary>Defines persistence operations required by authentication use cases.</summary>
public interface IUserRepository
{
    /// <summary>Gets a user by normalized email address.</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Adds a user to the persistence context.</summary>
    Task AddAsync(User user, CancellationToken cancellationToken);

    /// <summary>Persists all pending changes.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
