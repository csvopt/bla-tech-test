using TaskManager.Domain;
using Xunit;
using TaskStatus = TaskManager.Domain.TaskStatus;

namespace TaskManager.Application.Tests;

/// <summary>Tests task use cases, validation, ownership, and persistence coordination.</summary>
public sealed class TaskServiceTests
{
    private static readonly DateTimeOffset CurrentTime = new(2026, 8, 23, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    /// <summary>Verifies that creation uses the authenticated user and persists changes.</summary>
    [Fact]
    public async Task Create_UsesAuthenticatedUserAndPersists()
    {
        var repository = new FakeRepository();
        var service = CreateService(repository);

        var request = new CreateTaskRequest("Title", null, TaskStatus.Pending, null);
        var result = await service.CreateAsync(
            request,
            UserId,
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.Success, result.Type);
        Assert.Equal(UserId, repository.Tasks.Single().UserId);
        Assert.Equal(1, repository.SaveCount);
    }

    /// <summary>Verifies that invalid input is rejected before persistence.</summary>
    [Fact]
    public async Task Create_RejectsInvalidInputWithoutPersisting()
    {
        var repository = new FakeRepository();
        var service = CreateService(repository);

        var result = await service.CreateAsync(
            new CreateTaskRequest(" ", null, TaskStatus.Pending, null),
            UserId,
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.ValidationError, result.Type);
        Assert.Empty(repository.Tasks);
    }

    /// <summary>Verifies that a task owned by another user is treated as not found.</summary>
    [Fact]
    public async Task Get_ReturnsNotFoundForTaskOwnedByAnotherUser()
    {
        var repository = new FakeRepository();
        var task = new TaskItem("Title", null, TaskStatus.Pending, null, Guid.NewGuid());
        repository.Tasks.Add(task);

        var service = CreateService(repository);

        var result = await service.GetAsync(
            task.Id,
            UserId,
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.NotFound, result.Type);
    }

    /// <summary>Verifies that a past due date is rejected before persistence.</summary>
    [Fact]
    public async Task Create_RejectsDueDateInThePastWithoutPersisting()
    {
        var repository = new FakeRepository();
        var service = CreateService(repository);
        var request = new CreateTaskRequest(
            "Title",
            null,
            TaskStatus.Pending,
            CurrentTime.AddMinutes(-1));

        var result = await service.CreateAsync(
            request,
            UserId,
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.ValidationError, result.Type);
        Assert.Contains(nameof(CreateTaskRequest.DueDate), result.Errors!.Keys);
        Assert.Empty(repository.Tasks);
        Assert.Equal(0, repository.SaveCount);
    }

    /// <summary>Verifies that a due date equal to the current instant is accepted.</summary>
    [Fact]
    public async Task Create_AcceptsDueDateEqualToCurrentTime()
    {
        var repository = new FakeRepository();
        var service = CreateService(repository);
        var request = new CreateTaskRequest("Title", null, TaskStatus.Pending, CurrentTime);

        var result = await service.CreateAsync(
            request,
            UserId,
            TestContext.Current.CancellationToken);

        Assert.Equal(ResultType.Success, result.Type);
        Assert.Single(repository.Tasks);
    }

    private static TaskService CreateService(FakeRepository repository)
    {
        var timeProvider = new FixedTimeProvider(CurrentTime);
        return new TaskService(repository, timeProvider);
    }

    private sealed class FakeRepository : ITaskRepository
    {
        public List<TaskItem> Tasks { get; } = [];
        public int SaveCount { get; private set; }
        public Task<IReadOnlyList<TaskItem>> ListByUserAsync(Guid userId, CancellationToken token)
        {
            var tasks = Tasks.Where(task => task.UserId == userId).ToList();
            return Task.FromResult<IReadOnlyList<TaskItem>>(tasks);
        }

        public Task<TaskItem?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken token)
        {
            var task = Tasks.SingleOrDefault(task => task.Id == id && task.UserId == userId);
            return Task.FromResult(task);
        }

        public Task AddAsync(TaskItem task, CancellationToken token)
        {
            Tasks.Add(task);
            return Task.CompletedTask;
        }

        public void Remove(TaskItem task)
        {
            Tasks.Remove(task);
        }

        public Task SaveChangesAsync(CancellationToken token)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return currentTime;
        }
    }
}
