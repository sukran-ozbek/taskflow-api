using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TaskFlow.Application.Common;
using TaskFlow.Application.Projects;
using TaskFlow.Application.Tasks;
using TaskFlow.Domain.Entities;

namespace TaskFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ProjectAndTaskEndpointsTests(TaskFlowApiFactory factory)
{
    [Fact]
    public async Task Invalid_payload_returns_400_with_field_errors()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest("", null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").TryGetProperty("name", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Task_list_is_paged_and_filtered_by_status()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var project = await (await client.PostAsJsonAsync("/api/projects", new CreateProjectRequest("Launch", null)))
            .ReadAsAsync<ProjectResponse>();

        // 5 tasks, 3 of which are moved to Done.
        for (var i = 0; i < 5; i++)
        {
            var created = await (await client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks",
                new CreateTaskRequest($"Task {i}", null))).ReadAsAsync<TaskResponse>();

            if (i < 3)
            {
                var update = await client.PutAsJsonAsync($"/api/projects/{project.Id}/tasks/{created.Id}",
                    new UpdateTaskRequest(created.Title, null, TaskItemStatus.Done, TaskPriority.Medium, null),
                    ApiClientExtensions.Json);
                update.EnsureSuccessStatusCode();
            }
        }

        var response = await client.GetAsync($"/api/projects/{project.Id}/tasks?status=Done&page=2&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.ReadAsAsync<PagedResult<TaskResponse>>();
        page.TotalCount.Should().Be(3);
        page.TotalPages.Should().Be(2);
        page.Page.Should().Be(2);
        page.Items.Should().ContainSingle().Which.Status.Should().Be(TaskItemStatus.Done);
    }

    [Fact]
    public async Task A_user_cannot_see_another_users_project()
    {
        var owner = await factory.CreateAuthenticatedClientAsync();
        var stranger = await factory.CreateAuthenticatedClientAsync();
        var project = await (await owner.PostAsJsonAsync("/api/projects", new CreateProjectRequest("Private", null)))
            .ReadAsAsync<ProjectResponse>();

        var response = await stranger.GetAsync($"/api/projects/{project.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
