using TaskManager.Domain;

namespace TaskManager.Application;

/// <summary>
/// Coordinates task use cases, validation, ownership checks, and persistence.
/// </summary>
public sealed class TaskService(ITaskRepository repository, TimeProvider timeProvider)
{
    /// <summary>Lists tasks owned by a user.</summary>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>DTOs for all tasks owned by the user.</returns>
    public async Task<IReadOnlyList<TaskResponse>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var tasks = await repository.ListByUserAsync(userId, cancellationToken);
        var responses = tasks.Select(Map).ToList();

        return responses;
    }

    /// <summary>Gets an accessible task by identifier.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>A success result, or not found when the task is missing or belongs to another user.</returns>
    public async Task<Result<TaskResponse>> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var task = await repository.GetByIdAndUserAsync(id, userId, cancellationToken);
        if (task is null)
        {
            return Result<TaskResponse>.NotFound();
        }

        var response = Map(task);
        return Result<TaskResponse>.Success(response);
    }

    /// <summary>Validates and creates a task for the authenticated user.</summary>
    /// <param name="request">The requested task values.</param>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The created task or the validation errors.</returns>
    public async Task<Result<TaskResponse>> CreateAsync(CreateTaskRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var errors = Validate(request.Title, request.Description, request.Status);
        ValidateNewTaskDueDate(request.DueDate, errors);

        if (errors.Count > 0)
        {
            return Result<TaskResponse>.Invalid(errors);
        }

        var task = new TaskItem(request.Title!, request.Description, request.Status, request.DueDate, userId);
        await repository.AddAsync(task, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        var response = Map(task);
        return Result<TaskResponse>.Success(response);
    }

    /// <summary>Updates a task when it exists and belongs to the authenticated user.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="request">The new task values.</param>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The updated task, validation errors, or not found.</returns>
    public async Task<Result<TaskResponse>> UpdateAsync(Guid id, UpdateTaskRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var errors = Validate(request.Title, request.Description, request.Status);
        if (errors.Count > 0)
        {
            return Result<TaskResponse>.Invalid(errors);
        }

        var task = await repository.GetByIdAndUserAsync(id, userId, cancellationToken);
        if (task is null)
        {
            return Result<TaskResponse>.NotFound();
        }

        task.Update(request.Title!, request.Description, request.Status, request.DueDate);
        await repository.SaveChangesAsync(cancellationToken);
        var response = Map(task);
        return Result<TaskResponse>.Success(response);
    }

    /// <summary>Deletes a task when it exists and belongs to the authenticated user.</summary>
    /// <param name="id">The task identifier.</param>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>Success or not found.</returns>
    public async Task<Result> DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var task = await repository.GetByIdAndUserAsync(id, userId, cancellationToken);
        if (task is null)
        {
            return Result.NotFound();
        }

        repository.Remove(task);
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static Dictionary<string, string[]> Validate(string? title, string? description, Domain.TaskStatus status)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(title))
        {
            errors[nameof(CreateTaskRequest.Title)] = ["Title is required."];
        }
        else if (title.Trim().Length > 200)
        {
            errors[nameof(CreateTaskRequest.Title)] = ["Title must not exceed 200 characters."];
        }

        if (description?.Length > 2000)
        {
            errors[nameof(CreateTaskRequest.Description)] = ["Description must not exceed 2000 characters."];
        }

        if (!Enum.IsDefined(status))
        {
            errors[nameof(CreateTaskRequest.Status)] = ["Status is invalid."];
        }

        return errors;
    }

    private void ValidateNewTaskDueDate(
        DateTimeOffset? dueDate,
        IDictionary<string, string[]> errors)
    {
        if (dueDate.HasValue && dueDate.Value < timeProvider.GetUtcNow())
        {
            errors[nameof(CreateTaskRequest.DueDate)] = ["Due date cannot be in the past."];
        }
    }

    private static TaskResponse Map(TaskItem task)
    {
        return new TaskResponse(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDate);
    }
}
