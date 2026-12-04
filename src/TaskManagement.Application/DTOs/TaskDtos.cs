using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.DTOs;

public sealed record TaskDto(
    string Id,
    string UserId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CreateTaskRequest(
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDate);

public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime? DueDate);
