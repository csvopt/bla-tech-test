using TaskStatus = TaskManager.Domain.TaskStatus;

namespace TaskManager.Application;

/// <summary>Contains the client-supplied values used to create a task.</summary>
/// <param name="Title">The task title.</param>
/// <param name="Description">The optional task description.</param>
/// <param name="Status">The initial task status.</param>
/// <param name="DueDate">The optional due date, which cannot be in the past.</param>
public sealed record CreateTaskRequest(
    string? Title,
    string? Description,
    TaskStatus Status,
    DateTimeOffset? DueDate);

/// <summary>Contains the client-supplied values used to update a task.</summary>
/// <param name="Title">The new task title.</param>
/// <param name="Description">The new optional task description.</param>
/// <param name="Status">The new task status.</param>
/// <param name="DueDate">The new optional due date.</param>
public sealed record UpdateTaskRequest(
    string? Title,
    string? Description,
    TaskStatus Status,
    DateTimeOffset? DueDate);

/// <summary>Represents task data returned to an API client.</summary>
/// <param name="Id">The task identifier.</param>
/// <param name="Title">The task title.</param>
/// <param name="Description">The optional task description.</param>
/// <param name="Status">The current task status.</param>
/// <param name="DueDate">The optional task due date.</param>
public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    TaskStatus Status,
    DateTimeOffset? DueDate);

/// <summary>Identifies the outcome of an application operation.</summary>
public enum ResultType
{
    /// <summary>The operation completed successfully.</summary>
    Success,

    /// <summary>The supplied values failed validation.</summary>
    ValidationError,

    /// <summary>A resource with the same unique value already exists.</summary>
    Duplicate,

    /// <summary>The supplied authentication credentials are invalid.</summary>
    AuthenticationFailed,

    /// <summary>The requested resource does not exist or is not accessible to the user.</summary>
    NotFound
}

/// <summary>Represents an application operation result that contains a value on success.</summary>
/// <typeparam name="T">The success value type.</typeparam>
/// <param name="Type">The result outcome.</param>
/// <param name="Value">The optional success value.</param>
/// <param name="Errors">The optional validation errors.</param>
public sealed record Result<T>(ResultType Type, T? Value = default, IReadOnlyDictionary<string, string[]>? Errors = null)
{
    /// <summary>Creates a successful result.</summary>
    /// <param name="value">The operation value.</param>
    /// <returns>A successful result containing the value.</returns>
    public static Result<T> Success(T value)
    {
        return new Result<T>(ResultType.Success, value);
    }

    /// <summary>Creates a not-found result.</summary>
    /// <returns>A result that does not reveal whether the resource is missing or inaccessible.</returns>
    public static Result<T> NotFound()
    {
        return new Result<T>(ResultType.NotFound);
    }

    /// <summary>Creates a validation-error result.</summary>
    /// <param name="errors">The validation errors keyed by field name.</param>
    /// <returns>A result containing the validation errors.</returns>
    public static Result<T> Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        return new Result<T>(ResultType.ValidationError, Errors: errors);
    }

    /// <summary>Creates a duplicate-resource result.</summary>
    public static Result<T> Duplicate()
    {
        return new Result<T>(ResultType.Duplicate);
    }

    /// <summary>Creates an authentication-failed result.</summary>
    public static Result<T> AuthenticationFailed()
    {
        return new Result<T>(ResultType.AuthenticationFailed);
    }
}

/// <summary>Represents an application operation result without a success value.</summary>
/// <param name="Type">The result outcome.</param>
/// <param name="Errors">The optional validation errors.</param>
public sealed record Result(ResultType Type, IReadOnlyDictionary<string, string[]>? Errors = null)
{
    /// <summary>Creates a successful result.</summary>
    /// <returns>A successful result.</returns>
    public static Result Success()
    {
        return new Result(ResultType.Success);
    }

    /// <summary>Creates a not-found result.</summary>
    /// <returns>A result that does not reveal whether the resource is missing or inaccessible.</returns>
    public static Result NotFound()
    {
        return new Result(ResultType.NotFound);
    }

    /// <summary>Creates a validation-error result.</summary>
    /// <param name="errors">The validation errors keyed by field name.</param>
    /// <returns>A result containing the validation errors.</returns>
    public static Result Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        return new Result(ResultType.ValidationError, errors);
    }
}
