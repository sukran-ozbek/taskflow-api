using TaskFlow.Application.Auth;
using TaskFlow.Application.Projects;
using TaskFlow.Application.Tasks;
using TaskFlow.UnitTests.Fakes;

namespace TaskFlow.UnitTests;

/// <summary>Wires the real services to the in-memory fakes and real validators.</summary>
public sealed class TestContext
{
    public static readonly DateTime Now = new(2026, 1, 15, 9, 30, 0, DateTimeKind.Utc);

    public InMemoryStore Store { get; } = new();
    public FixedClock Clock { get; } = new(Now);
    public FakeCurrentUser CurrentUser { get; } = new(Guid.NewGuid());

    public AuthService CreateAuthService() => new(
        new FakeUserRepository(Store),
        new FakePasswordHasher(),
        new FakeTokenService(Clock),
        Clock,
        new RegisterRequestValidator(),
        new LoginRequestValidator());

    public ProjectService CreateProjectService() => new(
        new FakeProjectRepository(Store),
        CurrentUser,
        Clock,
        new CreateProjectRequestValidator(),
        new UpdateProjectRequestValidator(),
        new ProjectListQueryValidator());

    public TaskService CreateTaskService() => new(
        new FakeTaskRepository(Store),
        new FakeProjectRepository(Store),
        CurrentUser,
        Clock,
        new CreateTaskRequestValidator(),
        new UpdateTaskRequestValidator(),
        new TaskListQueryValidator());
}
