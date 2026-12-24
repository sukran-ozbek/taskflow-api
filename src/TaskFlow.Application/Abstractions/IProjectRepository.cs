using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Abstractions;

public interface IProjectRepository
{
    Task<Project?> GetForOwnerAsync(Guid projectId, Guid ownerId, CancellationToken ct = default);
    Task<bool> ExistsForOwnerAsync(Guid projectId, Guid ownerId, CancellationToken ct = default);
    Task<(IReadOnlyList<ProjectWithTaskCount> Items, int TotalCount)> GetPageForOwnerAsync(
        Guid ownerId, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountTasksAsync(Guid projectId, CancellationToken ct = default);
    Task AddAsync(Project project, CancellationToken ct = default);
    void Remove(Project project);
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Read model so the list endpoint gets task counts in one query instead of N+1.</summary>
public sealed record ProjectWithTaskCount(Project Project, int TaskCount);
