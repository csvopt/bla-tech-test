using Microsoft.EntityFrameworkCore;
using TaskManager.Application;
using TaskManager.Domain;

namespace TaskManager.Infrastructure;

/// <summary>Persists and retrieves tasks with EF Core.</summary>
/// <param name="context">The Task Manager database context.</param>
public sealed class TaskRepository(TaskManagerDbContext context) : ITaskRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskItem>> ListByUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var tasks = await context.Tasks
            .AsNoTracking()
            .Where(task => task.UserId == userId)
            .OrderBy(task => task.Id)
            .ToListAsync(cancellationToken);

        return tasks;
    }

    /// <inheritdoc />
    public async Task<TaskItem?> GetByIdAndUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var task = await context.Tasks.SingleOrDefaultAsync(
            task => task.Id == id && task.UserId == userId,
            cancellationToken);

        return task;
    }

    /// <inheritdoc />
    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await context.Tasks.AddAsync(task, cancellationToken);
    }

    /// <inheritdoc />
    public void Remove(TaskItem task)
    {
        context.Tasks.Remove(task);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
