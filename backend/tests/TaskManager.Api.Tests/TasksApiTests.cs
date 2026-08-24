using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskManager.Application;
using TaskManager.Infrastructure;
using Xunit;
using TaskStatus = TaskManager.Domain.TaskStatus;

namespace TaskManager.Api.Tests;

/// <summary>Tests authentication and task endpoints through the complete HTTP pipeline.</summary>
public sealed class TasksApiTests : IClassFixture<TaskApiFactory>
{
    private static readonly JsonSerializerOptions ApiJsonOptions = CreateApiJsonOptions();
    private readonly TaskApiFactory _factory;

    /// <summary>Initializes the API endpoint tests.</summary>
    public TasksApiTests(TaskApiFactory factory)
    {
        _factory = factory;
    }

    /// <summary>Verifies that the explicit public endpoint needs no token.</summary>
    [Fact]
    public async Task PublicEndpoint_WithoutAuthentication_ReturnsOk()
    {
        var response = await _factory.CreateClient().GetAsync(
            "/api/access/public",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Verifies that protected endpoints reject anonymous requests.</summary>
    [Fact]
    public async Task PrivateEndpoint_WithoutAuthentication_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync(
            "/api/access/private",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>Verifies that a JWT authenticates a protected request.</summary>
    [Fact]
    public async Task PrivateEndpoint_WithJwt_ReturnsOk()
    {
        var client = await CreateAuthenticatedClientAsync("private");
        var response = await client.GetAsync(
            "/api/access/private",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Verifies registration and duplicate-email handling.</summary>
    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var email = UniqueEmail("duplicate");
        var request = new RegisterRequest("User", email, "Password1!");

        var first = await client.PostAsJsonAsync(
            "/api/auth/register",
            request,
            TestContext.Current.CancellationToken);
        var duplicate = await client.PostAsJsonAsync(
            "/api/auth/register",
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    /// <summary>Verifies successful and invalid login responses.</summary>
    [Fact]
    public async Task Login_ValidAndInvalidCredentials_ReturnExpectedResponses()
    {
        var client = _factory.CreateClient();
        var email = UniqueEmail("login");
        await RegisterAsync(client, email);

        var successful = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "Password1!"),
            TestContext.Current.CancellationToken);
        var token = await successful.Content.ReadFromJsonAsync<AccessToken>(
            TestContext.Current.CancellationToken);
        var invalid = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "WrongPassword1!"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, successful.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(token?.Token));
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
    }

    /// <summary>Verifies CRUD responses and REST status-code conventions using a real JWT.</summary>
    [Fact]
    public async Task CompleteAuthenticationAndTaskFlow_Succeeds()
    {
        var client = await CreateAuthenticatedClientAsync("flow");
        var request = new CreateTaskRequest("Task", "Description", TaskStatus.Pending, null);
        var create = await client.PostAsJsonAsync(
            "/api/tasks",
            request,
            TestContext.Current.CancellationToken);
        var created = await create.Content.ReadFromJsonAsync<TaskResponse>(
            ApiJsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);
        Assert.NotNull(created);

        var get = await client.GetAsync(
            $"/api/tasks/{created.Id}",
            TestContext.Current.CancellationToken);
        var update = await client.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest("Updated", null, TaskStatus.Completed, null),
            TestContext.Current.CancellationToken);
        var delete = await client.DeleteAsync(
            $"/api/tasks/{created.Id}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    /// <summary>Verifies that another user's task is exposed only as not found.</summary>
    [Fact]
    public async Task ForeignTask_IsReturnedAsNotFound()
    {
        var owner = await CreateAuthenticatedClientAsync("owner");
        var createResponse = await owner.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Private", null, TaskStatus.Pending, null),
            TestContext.Current.CancellationToken);
        var created = await createResponse.Content.ReadFromJsonAsync<TaskResponse>(
            ApiJsonOptions,
            TestContext.Current.CancellationToken);

        var attacker = await CreateAuthenticatedClientAsync("attacker");
        var response = await attacker.GetAsync(
            $"/api/tasks/{created!.Id}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Verifies that invalid task input returns a bad request.</summary>
    [Fact]
    public async Task InvalidRequest_ReturnsBadRequest()
    {
        var client = await CreateAuthenticatedClientAsync("invalid-task");
        var response = await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("", null, TaskStatus.Pending, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Verifies that task statuses use the string values sent by the Angular client.</summary>
    [Fact]
    public async Task CreateTask_WithStringStatus_Succeeds()
    {
        var client = await CreateAuthenticatedClientAsync("string-status");
        using var content = new StringContent(
            """
            {
              "title": "Task from Angular",
              "description": null,
              "status": "Pending",
              "dueDate": null
            }
            """,
            Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync(
            "/api/tasks",
            content,
            TestContext.Current.CancellationToken);
        var created = await response.Content.ReadFromJsonAsync<TaskResponse>(
            ApiJsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(TaskStatus.Pending, created!.Status);
    }

    private static JsonSerializerOptions CreateApiJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    /// <summary>Verifies Swagger remains available in the test environment.</summary>
    [Fact]
    public async Task SwaggerDocument_IsAvailable()
    {
        var response = await _factory.CreateClient().GetAsync(
            "/swagger/v1/swagger.json",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string prefix)
    {
        var client = _factory.CreateClient();
        var email = UniqueEmail(prefix);
        await RegisterAsync(client, email);
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "Password1!"),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var accessToken = await response.Content.ReadFromJsonAsync<AccessToken>(
            TestContext.Current.CancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken!.Token);
        return client;
    }

    private static async Task RegisterAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Test User", email, "Password1!"),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string UniqueEmail(string prefix)
    {
        return $"{prefix}-{Guid.NewGuid():N}@example.com";
    }
}

/// <summary>Hosts the API with isolated SQLite persistence and real JWT authentication.</summary>
public sealed class TaskApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TaskManager", "Host=unused");
        builder.UseSetting("Jwt:Issuer", "TaskManager.Tests");
        builder.UseSetting("Jwt:Audience", "TaskManager.Tests");
        builder.UseSetting("Jwt:Key", "test-signing-key-that-is-long-enough-for-hmac-sha256");
        builder.UseSetting("Jwt:ExpirationMinutes", "15");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<TaskManagerDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<TaskManagerDbContext>>();
            services.AddDbContext<TaskManagerDbContext>(options => options.UseSqlite(_connection));
        });
    }

    /// <inheritdoc />
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
        context.Database.EnsureCreated();
        return host;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
