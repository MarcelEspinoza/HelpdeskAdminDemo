using System.Net;
using System.Net.Http.Json;
using HelpdeskAdmin.Api.Tests.Infrastructure;

namespace HelpdeskAdmin.Api.Tests.Integration;

public sealed class AuthorizationTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Theory]
    [InlineData("/api/dashboard")]
    [InlineData("/api/tickets")]
    [InlineData("/api/customers")]
    [InlineData("/api/users")]
    public async Task Anonymous_requests_to_protected_endpoints_get_401(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Agent_cannot_access_the_users_endpoint()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Agent_cannot_create_users()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.PostAsync("/api/users", JsonContent.Create(new
        {
            fullName = "Sneaky Agent",
            email = "sneaky@test.local",
            password = "Passw0rd!",
            role = "Admin"
        }));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_access_the_users_endpoint()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AdminEmail);

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/dashboard")]
    [InlineData("/api/tickets")]
    [InlineData("/api/customers")]
    [InlineData("/api/agents")]
    public async Task Agent_can_access_shared_endpoints(string url)
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_public()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
