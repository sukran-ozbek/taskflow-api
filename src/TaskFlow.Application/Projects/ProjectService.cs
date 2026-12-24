using FluentValidation;
using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Common;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Projects;

public interface IProjectService
{
    Task<PagedResult<ProjectResponse>> ListAsync(ProjectListQuery query, CancellationToken ct = default);
    Task<ProjectResponse> GetAsync(Guid projectId, CancellationToken ct = default);
    Task<ProjectResponse> CreateAsync(CreateProjectRequest request, CancellationToken ct = default);
    Task<ProjectResponse> UpdateAsync(Guid projectId, UpdateProjectRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid projectId, CancellationToken ct = default);
}

/// <summary>
/// Every operation is scoped to the current user: a project owned by someone else
/// is reported as "not found" so its existence is not leaked.
/// </summary>
public sealed class ProjectService(
    IProjectRepository projects,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<CreateProjectRequest> createValidator,
    IValidator<UpdateProjectRequest> updateValidator,
    IValidator<ProjectListQuery> listValidator) : IProjectService
{
    public async Task<PagedResult<ProjectResponse>> ListAsync(ProjectListQuery query, CancellationToken ct = default)
    {
        await listValidator.ValidateAndThrowAsync(query, ct);

        var (items, total) = await projects.GetPageForOwnerAsync(
            currentUser.UserId, query.Search?.Trim(), query.Page, query.PageSize, ct);

        var mapped = items.Select(x => ToResponse(x.Project, x.TaskCount)).ToList();
        return new PagedResult<ProjectResponse>(mapped, query.Page, query.PageSize, total);
    }

    public async Task<ProjectResponse> GetAsync(Guid projectId, CancellationToken ct = default)
    {
        var project = await GetOwnedProjectAsync(projectId, ct);
        var taskCount = await projects.CountTasksAsync(project.Id, ct);
        return ToResponse(project, taskCount);
    }

    public async Task<ProjectResponse> CreateAsync(CreateProjectRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);

        var project = new Project
        {
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            OwnerId = currentUser.UserId,
            CreatedAtUtc = clock.UtcNow
        };

        await projects.AddAsync(project, ct);
        await projects.SaveChangesAsync(ct);

        return ToResponse(project, 0);
    }

    public async Task<ProjectResponse> UpdateAsync(Guid projectId, UpdateProjectRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var project = await GetOwnedProjectAsync(projectId, ct);
        project.Name = request.Name.Trim();
        project.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        project.UpdatedAtUtc = clock.UtcNow;

        await projects.SaveChangesAsync(ct);

        var taskCount = await projects.CountTasksAsync(project.Id, ct);
        return ToResponse(project, taskCount);
    }

    public async Task DeleteAsync(Guid projectId, CancellationToken ct = default)
    {
        var project = await GetOwnedProjectAsync(projectId, ct);
        projects.Remove(project);
        await projects.SaveChangesAsync(ct);
    }

    private async Task<Project> GetOwnedProjectAsync(Guid projectId, CancellationToken ct) =>
        await projects.GetForOwnerAsync(projectId, currentUser.UserId, ct)
        ?? throw new NotFoundException("Project", projectId);

    private static ProjectResponse ToResponse(Project p, int taskCount) =>
        new(p.Id, p.Name, p.Description, taskCount, p.CreatedAtUtc, p.UpdatedAtUtc);
}
