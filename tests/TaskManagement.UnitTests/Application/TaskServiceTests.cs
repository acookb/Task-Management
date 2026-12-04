using FluentAssertions;
using Moq;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Services;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Application;

public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _tasks = new();
    private readonly Mock<IClock> _clock = new();
    private readonly DateTime _now = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    private const string UserId = "user-1";

    public TaskServiceTests()
    {
        _clock.SetupGet(c => c.UtcNow).Returns(_now);
    }

    private TaskService CreateSut() => new(_tasks.Object, _clock.Object);

    [Fact]
    public async Task CreateTaskAsync_PersistsTask_ForAuthenticatedUser()
    {
        var request = new CreateTaskRequest("Write tests", "TDD first", TaskItemStatus.Todo, null);

        var result = await CreateSut().CreateTaskAsync(UserId, request);

        result.Title.Should().Be("Write tests");
        result.UserId.Should().Be(UserId);
        result.Status.Should().Be(TaskItemStatus.Todo);
        _tasks.Verify(r => r.CreateAsync(It.Is<TaskItem>(t => t.UserId == UserId && t.Title == "Write tests"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateTaskAsync_ThrowsValidation_WhenTitleMissing()
    {
        var act = async () => await CreateSut().CreateTaskAsync(UserId, new CreateTaskRequest(" ", null, TaskItemStatus.Todo, null));

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*Title*");
    }

    [Fact]
    public async Task GetTaskAsync_ThrowsNotFound_WhenOwnedByAnotherUser()
    {
        _tasks.Setup(r => r.GetByIdAsync("task-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaskItem
            {
                Id = "task-1",
                UserId = "other-user",
                Title = "Secret",
                Status = TaskItemStatus.Todo,
                CreatedAt = _now,
                UpdatedAt = _now
            });

        var act = async () => await CreateSut().GetTaskAsync(UserId, "task-1");

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateTaskAsync_UpdatesFields_WhenOwner()
    {
        var existing = new TaskItem
        {
            Id = "task-1",
            UserId = UserId,
            Title = "Old",
            Description = "desc",
            Status = TaskItemStatus.Todo,
            CreatedAt = _now.AddDays(-1),
            UpdatedAt = _now.AddDays(-1)
        };
        _tasks.Setup(r => r.GetByIdAsync("task-1", It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var result = await CreateSut().UpdateTaskAsync(
            UserId,
            "task-1",
            new UpdateTaskRequest("New", "updated", TaskItemStatus.InProgress, _now.AddDays(2)));

        result.Title.Should().Be("New");
        result.Status.Should().Be(TaskItemStatus.InProgress);
        existing.UpdatedAt.Should().Be(_now);
        _tasks.Verify(r => r.UpdateAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteTaskAsync_HardDeletes_WhenOwner()
    {
        var existing = new TaskItem
        {
            Id = "task-1",
            UserId = UserId,
            Title = "Old",
            Status = TaskItemStatus.Done,
            CreatedAt = _now,
            UpdatedAt = _now
        };
        _tasks.Setup(r => r.GetByIdAsync("task-1", It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await CreateSut().DeleteTaskAsync(UserId, "task-1");

        _tasks.Verify(r => r.DeleteAsync("task-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTasksAsync_ReturnsOnlyMappedDtos()
    {
        _tasks.Setup(r => r.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskItem>
            {
                new()
                {
                    Id = "t1",
                    UserId = UserId,
                    Title = "A",
                    Status = TaskItemStatus.Todo,
                    CreatedAt = _now,
                    UpdatedAt = _now
                }
            });

        var result = await CreateSut().GetTasksAsync(UserId);

        result.Should().ContainSingle(t => t.Id == "t1" && t.Title == "A");
    }
}
