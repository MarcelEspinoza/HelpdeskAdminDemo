using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Tickets;
using HelpdeskAdmin.Api.Infrastructure.Querying;
using HelpdeskAdmin.Api.Tests.Infrastructure;

namespace HelpdeskAdmin.Api.Tests.Integration;

public sealed class TicketQueryTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Fact]
    public async Task Pages_through_all_tickets_newest_first()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var firstPage = await client.GetJsonAsync<PagedResult<TicketListItem>>("/api/tickets?page=1&pageSize=3");
        var lastPage = await client.GetJsonAsync<PagedResult<TicketListItem>>("/api/tickets?page=3&pageSize=3");

        Assert.Equal(8, firstPage.TotalCount);
        Assert.Equal(3, firstPage.TotalPages);
        Assert.Equal(3, firstPage.Items.Count);
        Assert.Equal("VPN connection drops every hour", firstPage.Items[0].Title);
        Assert.Equal(2, lastPage.Items.Count);
        Assert.Equal("Question about the data migration", lastPage.Items[^1].Title);
    }

    [Theory]
    [InlineData("status=Open", 2)]
    [InlineData("status=InProgress", 2)]
    [InlineData("status=Resolved", 3)]
    [InlineData("priority=Urgent", 2)]
    [InlineData("status=InProgress&priority=High", 1)]
    [InlineData("unassigned=true", 1)]
    [InlineData("search=vpn", 1)]
    [InlineData("search=NORTHWIND", 4)]
    [InlineData("search=nothing-matches-this", 0)]
    public async Task Filters_narrow_down_the_result(string filter, int expectedCount)
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var result = await client.GetJsonAsync<PagedResult<TicketListItem>>($"/api/tickets?{filter}");

        Assert.Equal(expectedCount, result.TotalCount);
        Assert.Equal(expectedCount, result.Items.Count);
    }

    [Fact]
    public async Task Filters_by_assignee()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var result = await client.GetJsonAsync<PagedResult<TicketListItem>>($"/api/tickets?assigneeId={factory.Data.AgentB.Id}");

        Assert.Equal(3, result.TotalCount);
        Assert.All(result.Items, ticket => Assert.Equal("Bea Agent", ticket.AssigneeName));
    }

    [Fact]
    public async Task Sorts_by_priority_descending()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var result = await client.GetJsonAsync<PagedResult<TicketListItem>>("/api/tickets?sortBy=priority&sortDirection=desc");

        var priorities = result.Items.Select(ticket => ticket.Priority).ToList();
        Assert.Equal(priorities.OrderByDescending(priority => priority), priorities);
        Assert.Equal(TicketPriority.Urgent, priorities[0]);
    }

    [Fact]
    public async Task Flags_tickets_that_breached_their_sla()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var result = await client.GetJsonAsync<PagedResult<TicketListItem>>("/api/tickets?pageSize=50");

        var breached = result.Items.Where(ticket => ticket.SlaBreached).Select(ticket => ticket.Title).Order().ToList();
        Assert.Equal(
            new[] { "Cannot export the sales report", "Dashboard loads very slowly", "Office printer is offline" },
            breached);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=500")]
    [InlineData("status=Unknown")]
    public async Task Invalid_query_parameters_get_400(string query)
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.GetAsync($"/api/tickets?{query}");

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }
}
