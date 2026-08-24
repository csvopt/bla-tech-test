using TaskManager.Domain;

namespace TaskManager.Application;

/// <summary>
/// Defines persistence operations required by the task use cases.
/// </summary>
public interface ITaskRepository
{
    /// <summary>Gets all tasks owned by the specified user.</summary>
    /// <param name="userId">The task owner's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The tasks owned by the user.</returns>
    Task<IReadOnlyList<TaskItem>> ListByUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Gets a task only when both its identifier and owner match.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="userId">The expected owner's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The matching task, or <see langword="null"/> when no accessible task exists.</returns>
    Task<TaskItem?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    /// <summary>Adds a task to the persistence context.</summary>
    /// <param name="task">The task to add.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>Marks a task for removal.</summary>
    /// <param name="task">The task to remove.</param>
    void Remove(TaskItem task);

    /// <summary>Persists all pending changes.</summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
