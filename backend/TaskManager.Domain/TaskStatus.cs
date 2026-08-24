namespace TaskManager.Domain;

/// <summary>
/// Represents the current progress state of a task.
/// </summary>
public enum TaskStatus
{
    /// <summary>The task has not been started.</summary>
    Pending,

    /// <summary>The task is currently being worked on.</summary>
    InProgress,

    /// <summary>The task has been completed.</summary>
    Completed
}
