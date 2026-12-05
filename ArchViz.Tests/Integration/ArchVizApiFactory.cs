using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using ArchViz.Application.Auth;
using ArchViz.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ArchViz.Tests.Integration;

/// <summary>
/// Starts the real API in memory against a temporary PostgreSQL database.
/// The database gets a unique name, is migrated before the API starts, and is dropped at the end.
/// Connection settings come from ARCHVIZ_TEST_CONNECTION_STRING, or from the API User Secrets
/// (ConnectionStrings:ArchViz) with only the database name replaced. The role must be allowed
/// to create and drop databases.
/// </summary>
public sealed class ArchVizApiFactory : WebApplicationFactory<Program>
{
    private readonly string _storageRoot =
        Path.Combine(Path.GetTempPath(), "archviz-tests", Guid.NewGuid().ToString("N"));

    public string ConnectionString { get; } = BuildConnectionString();

    public CapturingEmailSender Emails { get; } = new();

    public async Task CreateDatabaseAsync()
    {
        await using var db = NewDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task DropDatabaseAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var db = NewDbContext();
        await db.Database.EnsureDeletedAsync();

        if (Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development loads the User Secrets with the JWT key and seeds the roles.
        builder.UseEnvironment("Development");

        // UseSetting is visible while Program.cs registers services, unlike later configuration.
        builder.UseSetting("ConnectionStrings:ArchViz", ConnectionString);
        builder.UseSetting("ConnectionStrings:Redis", "");
        builder.UseSetting("Storage:RootPath", _storageRoot);
        builder.UseSetting("Seed:AdminEmail", "");
        builder.UseSetting("Seed:DemoPassword", "");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    private ArchVizDbContext NewDbContext() =>
        new(new DbContextOptionsBuilder<ArchVizDbContext>().UseNpgsql(ConnectionString).Options);

    private static string BuildConnectionString()
    {
        var configured = Environment.GetEnvironmentVariable("ARCHVIZ_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = new ConfigurationBuilder()
                .AddUserSecrets(typeof(Program).Assembly)
                .Build()
                .GetConnectionString("ArchViz");
        }

        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                "Set ARCHVIZ_TEST_CONNECTION_STRING or ConnectionStrings:ArchViz in the API User Secrets.");
        }

        return new NpgsqlConnectionStringBuilder(configured)
        {
            Database = $"archviz_test_{Guid.NewGuid():N}"
        }.ConnectionString;
    }
}

/// <summary>Keeps sent emails in memory so tests can read confirmation and reset tokens.</summary>
public sealed partial class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentDictionary<string, string> _lastBodyByRecipient = new(StringComparer.OrdinalIgnoreCase);

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        _lastBodyByRecipient[to] = htmlBody;
        return Task.CompletedTask;
    }

    /// <summary>Returns the token query parameter of the link in the last email to the recipient.</summary>
    public string TokenSentTo(string email)
    {
        if (!_lastBodyByRecipient.TryGetValue(email, out var body))
        {
            throw new InvalidOperationException($"No email was sent to {email}.");
        }

        var match = TokenPattern().Match(WebUtility.HtmlDecode(body));
        return match.Success
            ? Uri.UnescapeDataString(match.Groups[1].Value)
            : throw new InvalidOperationException("The email has no token link.");
    }

    [GeneratedRegex("[?&]token=([^&\"]+)")]
    private static partial Regex TokenPattern();
}
