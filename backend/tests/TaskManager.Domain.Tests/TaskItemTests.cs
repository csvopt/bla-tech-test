using TaskManager.Domain;
using Xunit;
using TaskStatus = TaskManager.Domain.TaskStatus;

namespace TaskManager.Domain.Tests;

/// <summary>Tests task domain invariants and normalization.</summary>
public sealed class TaskItemTests
{
    /// <summary>Verifies that construction normalizes values and assigns ownership.</summary>
    [Fact]
    public void Constructor_TrimsValuesAndProtectsOwnership()
    {
        var userId = Guid.NewGuid();
        var task = new TaskItem("  Title  ", "  Description  ", TaskStatus.Pending, null, userId);

        Assert.Equal("Title", task.Title);
        Assert.Equal("Description", task.Description);
        Assert.Equal(userId, task.UserId);
        Assert.NotEqual(Guid.Empty, task.Id);
    }

    /// <summary>Verifies that empty titles are rejected.</summary>
    /// <param name="title">The invalid title.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsEmptyTitle(string title)
    {
        Assert.Throws<ArgumentException>(
            () => new TaskItem(title, null, TaskStatus.Pending, null, Guid.NewGuid()));
    }

    /// <summary>Verifies that undefined task statuses are rejected.</summary>
    [Fact]
    public void Update_RejectsUnknownStatus()
    {
        var task = new TaskItem("Title", null, TaskStatus.Pending, null, Guid.NewGuid());
        Assert.Throws<ArgumentOutOfRangeException>(() => task.Update("Title", null, (TaskStatus)99, null));
    }
}
