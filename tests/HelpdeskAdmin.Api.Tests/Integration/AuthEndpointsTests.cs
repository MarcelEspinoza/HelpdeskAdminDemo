using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Auth;
using HelpdeskAdmin.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Tests.Integration;

public sealed class AuthEndpointsTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Fact]
    public async Task Admin_can_log_in_and_receives_a_token_with_the_admin_role()
    {
        var client = factory.CreateClient();

        var login = await client.LoginAsync(TestData.AdminEmail, TestData.Password);

        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.Equal(UserRole.Admin, login.User.Role);
        Assert.True(login.ExpiresAt > factory.Data.Now);
    }

    [Fact]
    public async Task Login_ignores_email_case_and_surrounding_spaces()
    {
        var client = factory.CreateClient();

        var login = await client.LoginAsync("  AGENT.A@test.local ", TestData.Password);

        Assert.Equal(TestData.AgentAEmail, login.User.Email);
    }

    [Theory]
    [InlineData(TestData.AdminEmail, "WrongPassword1")]
    [InlineData("nobody@test.local", TestData.Password)]
    [InlineData(TestData.InactiveEmail, TestData.Password)]
    public async Task Invalid_credentials_or_inactive_user_get_401_problem_details(string email, string password)
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.ReadAsync<ProblemDetails>();
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.Status);
    }

    [Fact]
    public async Task Malformed_login_request_gets_validation_errors()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "not-an-email", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.Contains("Password", problem.Errors.Keys);
    }

    [Fact]
    public async Task Current_user_endpoint_returns_the_signed_in_user()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentBEmail);

        var me = await client.GetJsonAsync<CurrentUserResponse>("/api/auth/me");

        Assert.Equal(factory.Data.AgentB.Id, me.Id);
        Assert.Equal(UserRole.Agent, me.Role);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var client = factory.CreateClient();
        var login = await client.LoginAsync(TestData.AdminEmail, TestData.Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken[..^4] + "abcd");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
