using TaskFlow.Application.Abstractions;
using TaskFlow.Domain.Entities;

namespace TaskFlow.UnitTests.Fakes;

/// <summary>
/// Hand-written in-memory fakes. They keep the unit tests free of a database and of a mocking
/// library, and they make the paging/filtering behaviour the services rely on explicit.
/// </summary>
public sealed class InMemoryStore
{
    public List<User> Users { get; } = new();
    public List<Project> Projects { get; } = new();
    public List<TaskItem> Tasks { get; } = new();
    public int SaveCount { get; set; }
}

public sealed class FakeUserRepository(InMemoryStore store) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        Task.FromResult(store.Users.FirstOrDefault(u => u.Email == email));

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        Task.FromResult(store.Users.Any(u => u.Email == email));

    public Task AddAsync(User user, CancellationToken ct = default)
    {
        store.Users.Add(user);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}

public sealed class FakeProjectRepository(InMemoryStore store) : IProjectRepository
{
    public Task<Project?> GetForOwnerAsync(Guid projectId, Guid ownerId, CancellationToken ct = default) =>
        Task.FromResult(store.Projects.FirstOrDefault(p => p.Id == projectId && p.OwnerId == ownerId));

    public Task<bool> ExistsForOwnerAsync(Guid projectId, Guid ownerId, CancellationToken ct = default) =>
        Task.FromResult(store.Projects.Any(p => p.Id == projectId && p.OwnerId == ownerId));

    public Task<(IReadOnlyList<ProjectWithTaskCount> Items, int TotalCount)> GetPageForOwnerAsync(
        Guid ownerId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = store.Projects.Where(p => p.OwnerId == ownerId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var all = query.OrderByDescending(p => p.CreatedAtUtc).ToList();
        IReadOnlyList<ProjectWithTaskCount> items = all
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProjectWithTaskCount(p, store.Tasks.Count(t => t.ProjectId == p.Id)))
            .ToList();

        return Task.FromResult((items, all.Count));
    }

    public Task<int> CountTasksAsync(Guid projectId, CancellationToken ct = default) =>
        Task.FromResult(store.Tasks.Count(t => t.ProjectId == projectId));

    public Task AddAsync(Project project, CancellationToken ct = default)
    {
        store.Projects.Add(project);
        return Task.CompletedTask;
    }

    public void Remove(Project project)
    {
        store.Projects.Remove(project);
        store.Tasks.RemoveAll(t => t.ProjectId == project.Id);
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}

public sealed class FakeTaskRepository(InMemoryStore store) : ITaskRepository
{
    public Task<TaskItem?> GetAsync(Guid projectId, Guid taskId, CancellationToken ct = default) =>
        Task.FromResult(store.Tasks.FirstOrDefault(t => t.Id == taskId && t.ProjectId == projectId));

    public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPageAsync(
        Guid projectId, TaskItemStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = store.Tasks.Where(t => t.ProjectId == projectId);
        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var all = query.OrderByDescending(t => t.CreatedAtUtc).ToList();
        IReadOnlyList<TaskItem> items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult((items, all.Count));
    }

    public Task AddAsync(TaskItem task, CancellationToken ct = default)
    {
        store.Tasks.Add(task);
        return Task.CompletedTask;
    }

    public void Remove(TaskItem task) => store.Tasks.Remove(task);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}
