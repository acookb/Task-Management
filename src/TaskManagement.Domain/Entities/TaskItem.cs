using TaskManagement.Domain.Enums;

namespace TaskManagement.Domain.Entities;

public sealed class TaskItem
{
    public required string Id { get; init; }
    public required string UserId { get; init; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public required TaskItemStatus Status { get; set; }
    public DateTime? DueDate { get; set; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; set; }
}
