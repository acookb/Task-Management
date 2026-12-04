using TaskManagement.Application.Abstractions;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Validation;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services;

public sealed class TaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly IClock _clock;

    public TaskService(ITaskRepository taskRepository, IClock clock)
    {
        _taskRepository = taskRepository;
        _clock = clock;
    }

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(string userId, CancellationToken cancellationToken = default)
    {
        EnsureUserId(userId);
        var tasks = await _taskRepository.GetByUserIdAsync(userId, cancellationToken);
        return tasks.Select(Map).ToList();
    }

    public async Task<TaskDto> GetTaskAsync(string userId, string taskId, CancellationToken cancellationToken = default)
    {
        EnsureUserId(userId);
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);
        return Map(task);
    }

    public async Task<TaskDto> CreateTaskAsync(string userId, CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        EnsureUserId(userId);
        ArgumentNullException.ThrowIfNull(request);

        TaskValidators.ValidateTitle(request.Title);
        TaskValidators.ValidateDescription(request.Description);
        TaskValidators.ValidateStatus(request.Status);

        var now = _clock.UtcNow;
        var task = new TaskItem
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = userId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = request.Status,
            DueDate = request.DueDate,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _taskRepository.CreateAsync(task, cancellationToken);
        return Map(task);
    }

    public async Task<TaskDto> UpdateTaskAsync(string userId, string taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        EnsureUserId(userId);
        ArgumentNullException.ThrowIfNull(request);

        TaskValidators.ValidateTitle(request.Title);
        TaskValidators.ValidateDescription(request.Description);
        TaskValidators.ValidateStatus(request.Status);

        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);
        task.Title = request.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        task.Status = request.Status;
        task.DueDate = request.DueDate;
        task.UpdatedAt = _clock.UtcNow;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        return Map(task);
    }

    public async Task DeleteTaskAsync(string userId, string taskId, CancellationToken cancellationToken = default)
    {
        EnsureUserId(userId);
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);
        await _taskRepository.DeleteAsync(task.Id, cancellationToken);
    }

    private async Task<TaskItem> GetOwnedTaskAsync(string userId, string taskId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(taskId))
        {
            throw new ValidationException("Task id is required.");
        }

        var task = await _taskRepository.GetByIdAsync(taskId, cancellationToken);
        if (task is null || !string.Equals(task.UserId, userId, StringComparison.Ordinal))
        {
            throw new NotFoundException("Task was not found.");
        }

        return task;
    }

    private static void EnsureUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ValidationException("User id is required.");
        }
    }

    private static TaskDto Map(TaskItem task) =>
        new(task.Id, task.UserId, task.Title, task.Description, task.Status, task.DueDate, task.CreatedAt, task.UpdatedAt);
}
