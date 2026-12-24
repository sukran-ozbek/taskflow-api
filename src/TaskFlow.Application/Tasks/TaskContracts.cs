using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Tasks;

public sealed record CreateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    DateOnly? DueDate = null);

public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate);

public sealed record TaskListQuery(
    int Page = 1,
    int PageSize = Common.Paging.DefaultPageSize,
    TaskItemStatus? Status = null);

public sealed record TaskResponse(
    Guid Id,
    Guid ProjectId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
