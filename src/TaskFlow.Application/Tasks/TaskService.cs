using FluentValidation;
using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Tasks;

public interface ITaskService
{
    Task<PagedResult<TaskResponse>> ListAsync(Guid projectId, TaskListQuery query, CancellationToken ct = default);
    Task<TaskResponse> GetAsync(Guid projectId, Guid taskId, CancellationToken ct = default);
    Task<TaskResponse> CreateAsync(Guid projectId, CreateTaskRequest request, CancellationToken ct = default);
    Task<TaskResponse> UpdateAsync(Guid projectId, Guid taskId, UpdateTaskRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid projectId, Guid taskId, CancellationToken ct = default);
}

public sealed class TaskService(
    ITaskRepository tasks,
    IProjectRepository projects,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<CreateTaskRequest> createValidator,
    IValidator<UpdateTaskRequest> updateValidator,
    IValidator<TaskListQuery> listValidator) : ITaskService
{
    public async Task<PagedResult<TaskResponse>> ListAsync(Guid projectId, TaskListQuery query, CancellationToken ct = default)
    {
        await listValidator.ValidateAndThrowAsync(query, ct);
        await EnsureProjectIsOwnedAsync(projectId, ct);

        var (items, total) = await tasks.GetPageAsync(projectId, query.Status, query.Page, query.PageSize, ct);
        return new PagedResult<TaskResponse>(items.Select(ToResponse).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<TaskResponse> GetAsync(Guid projectId, Guid taskId, CancellationToken ct = default)
    {
        await EnsureProjectIsOwnedAsync(projectId, ct);
        return ToResponse(await GetTaskAsync(projectId, taskId, ct));
    }

    public async Task<TaskResponse> CreateAsync(Guid projectId, CreateTaskRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        await EnsureProjectIsOwnedAsync(projectId, ct);

        var task = new TaskItem
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Priority = request.Priority,
            DueDate = request.DueDate,
            Status = TaskItemStatus.Todo,
            CreatedAtUtc = clock.UtcNow
        };

        await tasks.AddAsync(task, ct);
        await tasks.SaveChangesAsync(ct);

        return ToResponse(task);
    }

    public async Task<TaskResponse> UpdateAsync(Guid projectId, Guid taskId, UpdateTaskRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        await EnsureProjectIsOwnedAsync(projectId, ct);

        var task = await GetTaskAsync(projectId, taskId, ct);
        task.Title = request.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        task.Status = request.Status;
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.UpdatedAtUtc = clock.UtcNow;

        await tasks.SaveChangesAsync(ct);
        return ToResponse(task);
    }

    public async Task DeleteAsync(Guid projectId, Guid taskId, CancellationToken ct = default)
    {
        await EnsureProjectIsOwnedAsync(projectId, ct);
        var task = await GetTaskAsync(projectId, taskId, ct);
        tasks.Remove(task);
        await tasks.SaveChangesAsync(ct);
    }

    private async Task EnsureProjectIsOwnedAsync(Guid projectId, CancellationToken ct)
    {
        if (!await projects.ExistsForOwnerAsync(projectId, currentUser.UserId, ct))
        {
            throw new NotFoundException("Project", projectId);
        }
    }

    private async Task<TaskItem> GetTaskAsync(Guid projectId, Guid taskId, CancellationToken ct) =>
        await tasks.GetAsync(projectId, taskId, ct) ?? throw new NotFoundException("Task", taskId);

    private static TaskResponse ToResponse(TaskItem t) =>
        new(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.Priority, t.DueDate, t.CreatedAtUtc, t.UpdatedAtUtc);
}
