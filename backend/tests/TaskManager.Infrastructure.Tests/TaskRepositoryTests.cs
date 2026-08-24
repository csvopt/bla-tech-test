using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManager.Domain;
using Xunit;
using TaskStatus = TaskManager.Domain.TaskStatus;

namespace TaskManager.Infrastructure.Tests;

/// <summary>Tests EF Core task repository behavior against SQLite.</summary>
public sealed class TaskRepositoryTests
{
    /// <summary>Verifies that repository queries never return another user's tasks.</summary>
    [Fact]
    public async Task Queries_AreScopedToUser()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var options = new DbContextOptionsBuilder<TaskManagerDbContext>().UseSqlite(connection).Options;
        await using var context = new TaskManagerDbContext(options);
        await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        var owner = new User("Owner", "owner@example.com");
        owner.SetPasswordHash("hash");
        var otherUser = new User("Other", "other@example.com");
        otherUser.SetPasswordHash("hash");
        context.Users.AddRange(owner, otherUser);
        var own = new TaskItem("Own", null, TaskStatus.Pending, null, owner.Id);
        var other = new TaskItem("Other", null, TaskStatus.Pending, null, otherUser.Id);
        context.Tasks.AddRange(own, other);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var repository = new TaskRepository(context);

        var list = await repository.ListByUserAsync(owner.Id, TestContext.Current.CancellationToken);
        var foreignLookup = await repository.GetByIdAndUserAsync(
            other.Id,
            owner.Id,
            TestContext.Current.CancellationToken);

        Assert.Single(list);
        Assert.Equal(own.Id, list[0].Id);
        Assert.Null(foreignLookup);
    }
}
