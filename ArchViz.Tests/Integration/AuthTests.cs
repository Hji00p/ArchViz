using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ArchViz.Application.Auth;
using ArchViz.Application.Users;

namespace ArchViz.Tests.Integration;

public sealed class AuthTests : ApiTestBase
{
    private static Task<HttpResponseMessage> RefreshAsync(string refreshToken)
    {
        var client = Anonymous();
        return client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
    }

    [Test]
    public async Task Registered_user_is_a_client_and_me_returns_the_roles()
    {
        var user = await CreateUserAsync();

        var response = await user.Client.GetAsync("/api/auth/me");
        await ExpectAsync(response, HttpStatusCode.OK);
        var me = await ReadAsync(response);

        Assert.Multiple(() =>
        {
            Assert.That(me.GetProperty("userId").GetString(), Is.EqualTo(user.Id));
            Assert.That(me.GetProperty("roles").EnumerateArray().Select(role => role.GetString()),
                Is.EquivalentTo(new[] { Roles.Client }));
        });
    }

    [Test]
    public async Task Weak_password_is_rejected()
    {
        using var client = Anonymous();

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = $"weak-{Guid.NewGuid():N}@archviz.test", password = "short" });

        await ExpectAsync(response, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Wrong_password_returns_401()
    {
        var user = await CreateUserAsync();
        using var client = Anonymous();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "Wrong-Password-1" });

        await ExpectAsync(response, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Protected_endpoint_without_token_returns_401_and_wrong_role_returns_403()
    {
        using var anonymous = Anonymous();
        var visualizer = await CreateUserAsync(Roles.Visualizer);

        await ExpectAsync(await anonymous.GetAsync("/api/auth/me"), HttpStatusCode.Unauthorized);
        await ExpectAsync(await visualizer.Client.GetAsync("/api/orders/queue"), HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Refresh_rotates_the_token_and_the_old_one_stops_working()
    {
        var user = await CreateUserAsync();

        var first = await RefreshAsync(user.Tokens.RefreshToken);
        await ExpectAsync(first, HttpStatusCode.OK);
        var rotated = (await first.Content.ReadFromJsonAsync<AuthTokens>())!;

        Assert.That(rotated.RefreshToken, Is.Not.EqualTo(user.Tokens.RefreshToken));
        await ExpectAsync(await RefreshAsync(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Reusing_a_rotated_token_revokes_every_session_of_the_user()
    {
        var user = await CreateUserAsync();
        var otherSession = await LoginAsync(user.Email, user.Password);

        var rotated = (await (await RefreshAsync(user.Tokens.RefreshToken)).Content.ReadFromJsonAsync<AuthTokens>())!;

        // Someone replays the old token: the user's sessions are all ended as a precaution.
        await ExpectAsync(await RefreshAsync(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);

        await ExpectAsync(await RefreshAsync(rotated.RefreshToken), HttpStatusCode.Unauthorized);
        await ExpectAsync(await RefreshAsync(otherSession.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Two_simultaneous_refreshes_with_one_token_give_one_new_session()
    {
        var user = await CreateUserAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => RefreshAsync(user.Tokens.RefreshToken)));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1),
            "Exactly one of the parallel refresh requests may rotate the token.");
    }

    [Test]
    public async Task Logout_revokes_the_refresh_token()
    {
        var user = await CreateUserAsync();
        using var client = Anonymous();

        await ExpectAsync(
            await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = user.Tokens.RefreshToken }),
            HttpStatusCode.NoContent);

        await ExpectAsync(await RefreshAsync(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Password_reset_changes_the_password_and_ends_old_sessions()
    {
        var user = await CreateUserAsync();
        using var client = Anonymous();
        const string newPassword = "New-Password-2";

        await ExpectAsync(
            await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email }),
            HttpStatusCode.NoContent);

        var token = Factory.Emails.TokenSentTo(user.Email);
        await ExpectAsync(
            await client.PostAsJsonAsync("/api/auth/reset-password",
                new { email = user.Email, token, newPassword }),
            HttpStatusCode.NoContent);

        await ExpectAsync(await RefreshAsync(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
        await ExpectAsync(
            await client.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password }),
            HttpStatusCode.Unauthorized);
        Assert.That((await LoginAsync(user.Email, newPassword)).AccessToken, Is.Not.Empty);
    }

    [Test]
    public async Task Forgot_password_for_unknown_email_still_returns_204()
    {
        using var client = Anonymous();

        var response = await client.PostAsJsonAsync("/api/auth/forgot-password",
            new { email = $"nobody-{Guid.NewGuid():N}@archviz.test" });

        await ExpectAsync(response, HttpStatusCode.NoContent);
    }

    [Test]
    public async Task Email_confirmation_link_confirms_the_email()
    {
        var user = await CreateUserAsync();
        using var client = Anonymous();

        // Registration already sent the confirmation email.
        var token = Factory.Emails.TokenSentTo(user.Email);

        await ExpectAsync(
            await client.PostAsJsonAsync("/api/auth/confirm-email", new { userId = user.Id, token }),
            HttpStatusCode.NoContent);
    }

    [Test]
    public async Task Admin_cannot_remove_own_admin_role_and_locked_user_cannot_refresh()
    {
        var admin = await CreateUserAsync(Roles.Admin);
        var client = await CreateUserAsync();

        await ExpectAsync(
            await admin.Client.PutAsJsonAsync($"/api/admin/users/{admin.Id}/roles", new { roles = new[] { Roles.Manager } }),
            HttpStatusCode.Conflict);

        await ExpectAsync(
            await admin.Client.PutAsJsonAsync($"/api/admin/users/{client.Id}/lockout",
                new { until = DateTimeOffset.UtcNow.AddDays(1) }),
            HttpStatusCode.NoContent);

        await ExpectAsync(await RefreshAsync(client.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
    }
}
