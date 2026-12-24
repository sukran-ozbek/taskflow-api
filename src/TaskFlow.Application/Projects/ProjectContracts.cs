namespace TaskFlow.Application.Projects;

public sealed record CreateProjectRequest(string Name, string? Description);

public sealed record UpdateProjectRequest(string Name, string? Description);

public sealed record ProjectListQuery(int Page = 1, int PageSize = Common.Paging.DefaultPageSize, string? Search = null);

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string? Description,
    int TaskCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
