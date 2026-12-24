using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TaskFlow.Application.Auth;
using TaskFlow.Application.Common;
using TaskFlow.Application.Projects;

namespace TaskFlow.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthEndpointsTests(TaskFlowApiFactory factory)
{
    [Fact]
    public async Task Register_then_login_returns_a_token_that_unlocks_protected_endpoints()
    {
        var client = factory.CreateClient();
        var email = $"ada-{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Ada", "Password123"));
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123"));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await login.ReadAsAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var projects = await client.GetAsync("/api/projects");

        projects.StatusCode.Should().Be(HttpStatusCode.OK);
        (await projects.ReadAsAsync<PagedResult<ProjectResponse>>()).TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Protected_endpoint_without_a_token_returns_401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/projects");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401_problem_details()
    {
        var client = factory.CreateClient();
        var email = $"bob-{Guid.NewGuid():N}@example.com";
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Bob", "Password123"));

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPassword1"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }
}
