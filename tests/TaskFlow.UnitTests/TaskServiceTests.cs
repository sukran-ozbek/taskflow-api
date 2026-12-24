using FluentAssertions;
using TaskFlow.Application.Common;
using TaskFlow.Application.Tasks;
using TaskFlow.Domain.Entities;

namespace TaskFlow.UnitTests;

public class TaskServiceTests
{
    private readonly TestContext _ctx = new();
    private readonly Project _ownProject;

    public TaskServiceTests()
    {
        _ownProject = new Project { Name = "Mine", OwnerId = _ctx.CurrentUser.UserId };
        _ctx.Store.Projects.Add(_ownProject);
    }

    [Fact]
    public async Task Create_starts_a_new_task_in_Todo()
    {
        var sut = _ctx.CreateTaskService();

        var task = await sut.CreateAsync(_ownProject.Id,
            new CreateTaskRequest("Write tests", null, TaskPriority.High, new DateOnly(2026, 2, 1)));

        task.Status.Should().Be(TaskItemStatus.Todo);
        task.Priority.Should().Be(TaskPriority.High);
        task.ProjectId.Should().Be(_ownProject.Id);
        _ctx.Store.Tasks.Should().ContainSingle();
    }

    [Fact]
    public async Task Create_in_a_project_owned_by_someone_else_throws_not_found()
    {
        var foreign = new Project { Name = "Theirs", OwnerId = Guid.NewGuid() };
        _ctx.Store.Projects.Add(foreign);
        var sut = _ctx.CreateTaskService();

        var act = () => sut.CreateAsync(foreign.Id, new CreateTaskRequest("Sneaky", null));

        await act.Should().ThrowAsync<NotFoundException>();
        _ctx.Store.Tasks.Should().BeEmpty();
    }

    [Fact]
    public async Task List_filters_by_status_and_pages_the_result()
    {
        for (var i = 0; i < 7; i++)
        {
            _ctx.Store.Tasks.Add(new TaskItem
            {
                ProjectId = _ownProject.Id,
                Title = $"Task {i}",
                Status = i % 2 == 0 ? TaskItemStatus.Done : TaskItemStatus.Todo,
                CreatedAtUtc = TestContext.Now.AddMinutes(i)
            });
        }
        var sut = _ctx.CreateTaskService();

        var page = await sut.ListAsync(_ownProject.Id, new TaskListQuery(Page: 1, PageSize: 3, Status: TaskItemStatus.Done));

        page.TotalCount.Should().Be(4);
        page.Items.Should().HaveCount(3).And.OnlyContain(t => t.Status == TaskItemStatus.Done);
        page.Items.First().Title.Should().Be("Task 6");
    }

    [Fact]
    public async Task Update_moves_the_task_to_a_new_status()
    {
        var sut = _ctx.CreateTaskService();
        var created = await sut.CreateAsync(_ownProject.Id, new CreateTaskRequest("Ship it", null));
        _ctx.Clock.UtcNow = TestContext.Now.AddDays(1);

        var updated = await sut.UpdateAsync(_ownProject.Id, created.Id,
            new UpdateTaskRequest("Ship it", "Done today", TaskItemStatus.Done, TaskPriority.Medium, null));

        updated.Status.Should().Be(TaskItemStatus.Done);
        updated.UpdatedAtUtc.Should().Be(TestContext.Now.AddDays(1));
    }

    [Fact]
    public async Task Update_a_task_that_does_not_exist_throws_not_found()
    {
        var sut = _ctx.CreateTaskService();

        var act = () => sut.UpdateAsync(_ownProject.Id, Guid.NewGuid(),
            new UpdateTaskRequest("Ghost", null, TaskItemStatus.Todo, TaskPriority.Low, null));

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
