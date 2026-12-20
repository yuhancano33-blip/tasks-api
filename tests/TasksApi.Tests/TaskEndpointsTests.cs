using System.Net;
using System.Net.Http.Json;
using TasksApi.Domain;
using TasksApi.Dtos;

namespace TasksApi.Tests;

public class TaskEndpointsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TaskEndpointsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tasks_WithoutToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Then_GetById_ReturnsTask()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        var created = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Write README", "Explain the project", null));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var task = await created.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions.Default);

        var fetched = await client.GetFromJsonAsync<TaskResponse>($"/api/tasks/{task!.Id}", JsonOptions.Default);

        Assert.Equal("Write README", fetched!.Title);
        Assert.Equal(TaskState.Pending, fetched.State);
    }

    [Fact]
    public async Task Create_WithoutTitle_ReturnsBadRequest()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { description = "No title" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ChangesState()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        var created = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Fix bug", null, null));
        var task = await created.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions.Default);

        var response = await client.PutAsJsonAsync($"/api/tasks/{task!.Id}",
            new UpdateTaskRequest("Fix bug", "Done in PR #1", null, TaskState.Done), JsonOptions.Default);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions.Default);
        Assert.Equal(TaskState.Done, updated!.State);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task Delete_RemovesTask()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        var created = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Temporary", null, null));
        var task = await created.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions.Default);

        var delete = await client.DeleteAsync($"/api/tasks/{task!.Id}");
        var get = await client.GetAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task User_CannotSeeAnotherUsersTask()
    {
        var owner = await _factory.CreateAuthenticatedClientAsync();
        var stranger = await _factory.CreateAuthenticatedClientAsync();
        var created = await owner.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Private", null, null));
        var task = await created.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions.Default);

        var response = await stranger.GetAsync($"/api/tasks/{task!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_FiltersByState_AndPaginates()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        for (var i = 1; i <= 3; i++)
        {
            await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest($"Task {i}", null, null));
        }

        var created = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Finished", null, null));
        var finished = await created.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions.Default);
        await client.PutAsJsonAsync($"/api/tasks/{finished!.Id}",
            new UpdateTaskRequest("Finished", null, null, TaskState.Done), JsonOptions.Default);

        var pending = await client.GetFromJsonAsync<PagedResponse<TaskResponse>>("/api/tasks?state=Pending&page=1&pageSize=2", JsonOptions.Default);
        var done = await client.GetFromJsonAsync<PagedResponse<TaskResponse>>("/api/tasks?state=Done", JsonOptions.Default);

        Assert.Equal(3, pending!.TotalCount);
        Assert.Equal(2, pending.Items.Count);
        Assert.Single(done!.Items);
    }

    [Fact]
    public async Task Cors_AllowsTheVueDevServer()
    {
        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/tasks");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.Equal("http://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
