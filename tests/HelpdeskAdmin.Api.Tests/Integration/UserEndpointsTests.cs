using System.Net;
using System.Net.Http.Json;
using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Users;
using HelpdeskAdmin.Api.Tests.Infrastructure;

namespace HelpdeskAdmin.Api.Tests.Integration;

public sealed class UserEndpointsTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Fact]
    public async Task Admin_creates_a_user_who_can_then_log_in()
    {
        var admin = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);

        var response = await admin.PostAsJsonAsync("/api/users", new
        {
            fullName = "Nina New",
            email = "Nina.New@test.local",
            password = "Welcome42",
            role = "Agent"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.ReadAsync<UserListItem>();
        Assert.Equal("nina.new@test.local", user.Email);
        Assert.True(user.IsActive);

        var login = await factory.CreateClient().LoginAsync("nina.new@test.local", "Welcome42");
        Assert.Equal(UserRole.Agent, login.User.Role);
    }

    [Fact]
    public async Task Duplicate_email_returns_409()
    {
        var admin = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);

        var response = await admin.PostAsJsonAsync("/api/users", new
        {
            fullName = "Second Alan",
            email = TestData.AgentAEmail,
            password = "Welcome42",
            role = "Agent"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Weak_password_is_rejected()
    {
        var admin = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);

        var response = await admin.PostAsJsonAsync("/api/users", new
        {
            fullName = "Weak Password",
            email = "weak@test.local",
            password = "onlyletters",
            role = "Agent"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_deactivate_their_own_account()
    {
        var admin = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);

        var response = await admin.PatchAsJsonAsync($"/api/users/{factory.Data.Admin.Id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Deactivated_user_can_no_longer_log_in_and_reactivated_user_can()
    {
        var admin = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);
        var created = await (await admin.PostAsJsonAsync("/api/users", new
        {
            fullName = "Toggle User",
            email = "toggle@test.local",
            password = "Welcome42",
            role = "Agent"
        })).ReadAsync<UserListItem>();

        (await admin.PatchAsJsonAsync($"/api/users/{created.Id}/status", new { isActive = false })).EnsureSuccessStatusCode();
        var rejected = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "toggle@test.local", password = "Welcome42" });

        (await admin.PatchAsJsonAsync($"/api/users/{created.Id}/status", new { isActive = true })).EnsureSuccessStatusCode();
        var accepted = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "toggle@test.local", password = "Welcome42" });

        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task Admin_can_promote_an_agent()
    {
        var admin = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);
        var created = await (await admin.PostAsJsonAsync("/api/users", new
        {
            fullName = "Promoted User",
            email = "promoted@test.local",
            password = "Welcome42",
            role = "Agent"
        })).ReadAsync<UserListItem>();

        var response = await admin.PatchAsJsonAsync($"/api/users/{created.Id}/role", new { role = "Admin" });

        response.EnsureSuccessStatusCode();
        Assert.Equal(UserRole.Admin, (await response.ReadAsync<UserListItem>()).Role);
    }
}
