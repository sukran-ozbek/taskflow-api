using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Abstractions;

public interface ITaskRepository
{
    Task<TaskItem?> GetAsync(Guid projectId, Guid taskId, CancellationToken ct = default);
    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPageAsync(
        Guid projectId, TaskItemStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task AddAsync(TaskItem task, CancellationToken ct = default);
    void Remove(TaskItem task);
    Task SaveChangesAsync(CancellationToken ct = default);
}
