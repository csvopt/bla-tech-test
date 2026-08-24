namespace TaskManager.Domain;

/// <summary>
/// Represents a task owned by a single user.
/// </summary>
public sealed class TaskItem
{
    private TaskItem()
    {
    }

    /// <summary>
    /// Initializes a new task and protects its domain invariants.
    /// </summary>
    /// <param name="title">The task title.</param>
    /// <param name="description">The optional task description.</param>
    /// <param name="status">The initial task status.</param>
    /// <param name="dueDate">The optional due date.</param>
    /// <param name="userId">The identifier of the task owner.</param>
    /// <exception cref="ArgumentException">Thrown when the title or user identifier is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the status is not defined.</exception>
    public TaskItem(string title, string? description, TaskStatus status, DateTimeOffset? dueDate, Guid userId)
    {
        Id = Guid.NewGuid();
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User identifier cannot be empty.", nameof(userId));
        }

        UserId = userId;
        Update(title, description, status, dueDate);
    }

    /// <summary>Gets the task identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the task title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Gets the optional task description.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the current task status.</summary>
    public TaskStatus Status { get; private set; }

    /// <summary>Gets the optional task due date.</summary>
    public DateTimeOffset? DueDate { get; private set; }

    /// <summary>Gets the identifier of the user who owns the task.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the user who owns the task.</summary>
    public User User { get; private set; } = null!;

    /// <summary>
    /// Updates the editable task values while preserving domain invariants.
    /// </summary>
    /// <param name="title">The new title.</param>
    /// <param name="description">The new optional description.</param>
    /// <param name="status">The new status.</param>
    /// <param name="dueDate">The new optional due date.</param>
    /// <exception cref="ArgumentException">Thrown when the title is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the status is not defined.</exception>
    public void Update(string title, string? description, TaskStatus status, DateTimeOffset? dueDate)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        Title = Require(title, nameof(title));

        if (string.IsNullOrWhiteSpace(description))
        {
            Description = null;
        }
        else
        {
            Description = description.Trim();
        }

        Status = status;
        DueDate = dueDate;
    }

    private static string Require(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be empty.", parameterName);
        }

        return value.Trim();
    }
}
