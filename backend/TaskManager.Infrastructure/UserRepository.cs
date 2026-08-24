using Microsoft.EntityFrameworkCore;
using TaskManager.Application;
using TaskManager.Domain;

namespace TaskManager.Infrastructure;

/// <summary>Persists and retrieves users with EF Core.</summary>
public sealed class UserRepository(TaskManagerDbContext context) : IUserRepository
{
    /// <inheritdoc />
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(email);
        return context.Users.SingleOrDefaultAsync(
            user => user.Email == normalizedEmail,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await context.Users.AddAsync(user, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
