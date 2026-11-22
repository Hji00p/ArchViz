using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ArchViz.Application.Auth;
using ArchViz.Application.Users;
using ArchViz.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace ArchViz.Tests.Integration;

/// <summary>Creates one API and one temporary database for all integration tests of the run.</summary>
[SetUpFixture]
public sealed class IntegrationTestSetup
{
    public static ArchVizApiFactory Factory { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        Factory = new ArchVizApiFactory();
        await Factory.CreateDatabaseAsync();

        // Starts the host: Program.cs seeds the roles on start.
        Factory.CreateClient().Dispose();
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (Factory is null)
        {
            return;
        }

        await Factory.DisposeAsync();
        await Factory.DropDatabaseAsync();
    }
}

/// <summary>A signed-in test user with an HTTP client that sends their access token.</summary>
public sealed record TestUser(string Id, string Email, string Password, AuthTokens Tokens, HttpClient Client);

/// <summary>Helpers shared by the integration tests. Every user gets a unique email, so tests do not collide.</summary>
public abstract class ApiTestBase
{
    protected const string Password = "Test-Password-1";

    protected static ArchVizApiFactory Factory => IntegrationTestSetup.Factory;

    protected static HttpClient Anonymous() => Factory.CreateClient();

    /// <summary>Registers a user (Client by default), sets the roles directly, and signs them in.</summary>
    protected static async Task<TestUser> CreateUserAsync(params string[] roles)
    {
        var email = $"user-{Guid.NewGuid():N}@archviz.test";
        using var anonymous = Anonymous();

        var register = await anonymous.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        await ExpectAsync(register, HttpStatusCode.OK);
        var userId = (await ReadAsync(register)).GetProperty("userId").GetString()!;

        if (roles.Length > 0)
        {
            using var scope = Factory.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = (await users.FindByIdAsync(userId))!;
            await users.RemoveFromRoleAsync(user, Roles.Client);
            await users.AddToRolesAsync(user, roles);
        }

        var tokens = await LoginAsync(email, Password);
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        return new TestUser(userId, email, Password, tokens, client);
    }

    protected static async Task<AuthTokens> LoginAsync(string email, string password)
    {
        using var anonymous = Anonymous();
        var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { email, password });
        await ExpectAsync(response, HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<AuthTokens>())!;
    }

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(text)
            ? default
            : JsonDocument.Parse(text).RootElement.Clone();
    }

    /// <summary>Asserts the status and shows the response body when it differs.</summary>
    protected static async Task ExpectAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery}: " +
                        $"expected {(int)expected} {expected}, got {(int)response.StatusCode} {response.StatusCode}. Body: {body}");
        }
    }

    /// <summary>Sends the request, checks the status, and returns the "id" of a 201 response.</summary>
    protected static async Task<int> CreatedIdAsync(Task<HttpResponseMessage> request)
    {
        var response = await request;
        await ExpectAsync(response, HttpStatusCode.Created);
        return (await ReadAsync(response)).GetProperty("id").GetInt32();
    }
}
