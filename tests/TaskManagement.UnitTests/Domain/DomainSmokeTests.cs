using FluentAssertions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Domain;

public class DomainSmokeTests
{
    [Fact]
    public void TaskItem_CanBeCreated_WithValidValues()
    {
        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = Guid.NewGuid().ToString("N"),
            Title = "Sample",
            Description = null,
            Status = TaskItemStatus.Todo,
            DueDate = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        task.Title.Should().Be("Sample");
        task.Status.Should().Be(TaskItemStatus.Todo);
    }
}
