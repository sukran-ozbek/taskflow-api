using FluentAssertions;
using FluentValidation;
using TaskFlow.Application.Common;
using TaskFlow.Application.Projects;
using TaskFlow.Domain.Entities;

namespace TaskFlow.UnitTests;

public class ProjectServiceTests
{
    private readonly TestContext _ctx = new();

    [Fact]
    public async Task Create_assigns_the_current_user_as_owner_and_trims_input()
    {
        var sut = _ctx.CreateProjectService();

        var result = await sut.CreateAsync(new CreateProjectRequest("  Website relaunch ", "   "));

        var project = _ctx.Store.Projects.Should().ContainSingle().Subject;
        project.OwnerId.Should().Be(_ctx.CurrentUser.UserId);
        project.Name.Should().Be("Website relaunch");
        project.Description.Should().BeNull();
        result.CreatedAtUtc.Should().Be(TestContext.Now);
        result.TaskCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_with_empty_name_throws_validation_error()
    {
        var sut = _ctx.CreateProjectService();

        var act = () => sut.CreateAsync(new CreateProjectRequest("", null));

        await act.Should().ThrowAsync<ValidationException>();
        _ctx.Store.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Get_a_project_owned_by_someone_else_throws_not_found()
    {
        var foreign = new Project { Name = "Not yours", OwnerId = Guid.NewGuid() };
        _ctx.Store.Projects.Add(foreign);
        var sut = _ctx.CreateProjectService();

        var act = () => sut.GetAsync(foreign.Id);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Update_changes_fields_and_sets_updated_timestamp()
    {
        var sut = _ctx.CreateProjectService();
        var created = await sut.CreateAsync(new CreateProjectRequest("Old name", null));
        _ctx.Clock.UtcNow = TestContext.Now.AddHours(2);

        var updated = await sut.UpdateAsync(created.Id, new UpdateProjectRequest("New name", "Details"));

        updated.Name.Should().Be("New name");
        updated.Description.Should().Be("Details");
        updated.UpdatedAtUtc.Should().Be(TestContext.Now.AddHours(2));
    }

    [Fact]
    public async Task List_returns_only_own_projects_with_paging_metadata()
    {
        for (var i = 0; i < 5; i++)
        {
            _ctx.Store.Projects.Add(new Project
            {
                Name = $"Project {i}",
                OwnerId = _ctx.CurrentUser.UserId,
                CreatedAtUtc = TestContext.Now.AddMinutes(i)
            });
        }
        _ctx.Store.Projects.Add(new Project { Name = "Someone else's", OwnerId = Guid.NewGuid() });
        var sut = _ctx.CreateProjectService();

        var page = await sut.ListAsync(new ProjectListQuery(Page: 2, PageSize: 2));

        page.TotalCount.Should().Be(5);
        page.TotalPages.Should().Be(3);
        page.HasNextPage.Should().BeTrue();
        page.Items.Select(p => p.Name).Should().Equal("Project 2", "Project 1");
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, Paging.MaxPageSize + 1)]
    public async Task List_rejects_invalid_paging_parameters(int page, int pageSize)
    {
        var sut = _ctx.CreateProjectService();

        var act = () => sut.ListAsync(new ProjectListQuery(page, pageSize));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Delete_removes_the_project_and_its_tasks()
    {
        var sut = _ctx.CreateProjectService();
        var created = await sut.CreateAsync(new CreateProjectRequest("Temp", null));
        _ctx.Store.Tasks.Add(new TaskItem { ProjectId = created.Id, Title = "Child" });

        await sut.DeleteAsync(created.Id);

        _ctx.Store.Projects.Should().BeEmpty();
        _ctx.Store.Tasks.Should().BeEmpty();
    }
}
