using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<TaskItem?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task CreateAsync(TaskItem task, CancellationToken cancellationToken = default);
    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
