using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Abstractions;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

internal sealed class ProjectRepository(AppDbContext db) : IProjectRepository
{
    public Task<Project?> GetForOwnerAsync(Guid projectId, Guid ownerId, CancellationToken ct = default) =>
        db.Projects.FirstOrDefaultAsync(p => p.Id == projectId && p.OwnerId == ownerId, ct);

    public Task<bool> ExistsForOwnerAsync(Guid projectId, Guid ownerId, CancellationToken ct = default) =>
        db.Projects.AnyAsync(p => p.Id == projectId && p.OwnerId == ownerId, ct);

    public async Task<(IReadOnlyList<ProjectWithTaskCount> Items, int TotalCount)> GetPageForOwnerAsync(
        Guid ownerId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Projects.AsNoTracking().Where(p => p.OwnerId == ownerId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // ILike = case-insensitive LIKE in PostgreSQL.
            query = query.Where(p => EF.Functions.ILike(p.Name, $"%{search}%"));
        }

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new { Project = p, TaskCount = p.Tasks.Count })
            .ToListAsync(ct);

        return (rows.Select(r => new ProjectWithTaskCount(r.Project, r.TaskCount)).ToList(), total);
    }

    public Task<int> CountTasksAsync(Guid projectId, CancellationToken ct = default) =>
        db.Tasks.CountAsync(t => t.ProjectId == projectId, ct);

    public async Task AddAsync(Project project, CancellationToken ct = default) =>
        await db.Projects.AddAsync(project, ct);

    public void Remove(Project project) => db.Projects.Remove(project);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
