using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskManager.Domain;
using TaskStatus = TaskManager.Domain.TaskStatus;

namespace TaskManager.Infrastructure;

/// <summary>Creates development-only demo credentials and tasks.</summary>
public sealed class DemoDataSeeder(
    TaskManagerDbContext context,
    IPasswordHasher<User> passwordHasher,
    IOptions<DemoDataOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>Seeds demo data when enabled and not already present.</summary>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var demo = options.Value;
        if (!demo.Enabled)
        {
            return;
        }

        var email = User.NormalizeEmail(demo.Email);
        var user = await context.Users.SingleOrDefaultAsync(
            candidate => candidate.Email == email,
            cancellationToken);

        if (user is null)
        {
            user = new User(demo.Name, email);
            var passwordHash = passwordHasher.HashPassword(user, demo.Password);
            user.SetPasswordHash(passwordHash);
            await context.Users.AddAsync(user, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        var hasTasks = await context.Tasks.AnyAsync(
            task => task.UserId == user.Id,
            cancellationToken);
        if (hasTasks)
        {
            return;
        }

        var today = timeProvider.GetUtcNow();
        var tasks = new[]
        {
            new TaskItem("Review the exercise", "Read the complete requirements.", TaskStatus.Completed, today.AddDays(1), user.Id),
            new TaskItem("Build the frontend", "Connect the responsive UI to the API.", TaskStatus.InProgress, today.AddDays(5), user.Id),
            new TaskItem("Prepare the presentation", "Document decisions and the GenAI review process.", TaskStatus.Pending, today.AddDays(7), user.Id)
        };

        await context.Tasks.AddRangeAsync(tasks, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
