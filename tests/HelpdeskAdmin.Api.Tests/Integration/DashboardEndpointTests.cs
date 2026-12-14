using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Dashboard;
using HelpdeskAdmin.Api.Tests.Infrastructure;

namespace HelpdeskAdmin.Api.Tests.Integration;

public sealed class DashboardEndpointTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Fact]
    public async Task Kpis_reflect_the_current_ticket_data()
    {
        var dashboard = await GetDashboardAsync();

        Assert.Equal(new DashboardKpis(
                OpenTickets: 2,
                InProgressTickets: 2,
                ResolvedLast7Days: 2,
                AverageResolutionHours: 17.3,
                SlaBreaches: 3),
            dashboard.Kpis);
    }

    [Fact]
    public async Task Tickets_created_per_day_cover_the_whole_period()
    {
        var dashboard = await GetDashboardAsync();
        var today = DateOnly.FromDateTime(factory.Data.Now);

        Assert.Equal(DashboardService.PeriodDays, dashboard.TicketsCreatedPerDay.Count);
        Assert.Equal(today, dashboard.TicketsCreatedPerDay[^1].Date);
        Assert.Equal(7, dashboard.TicketsCreatedPerDay.Sum(day => day.Count));
    }

    [Fact]
    public async Task Tickets_by_priority_count_tickets_created_in_the_period()
    {
        var dashboard = await GetDashboardAsync();

        var byPriority = dashboard.TicketsByPriority.ToDictionary(item => item.Priority, item => item.Count);
        Assert.Equal(1, byPriority[TicketPriority.Low]);
        Assert.Equal(2, byPriority[TicketPriority.Medium]);
        Assert.Equal(2, byPriority[TicketPriority.High]);
        Assert.Equal(2, byPriority[TicketPriority.Urgent]);
    }

    [Fact]
    public async Task Tickets_by_agent_split_open_and_resolved_work()
    {
        var dashboard = await GetDashboardAsync();
        var data = factory.Data;

        Assert.Equal(
            new[]
            {
                new AgentTicketCount(data.AgentA.Id, "Alan Agent", Open: 2, Resolved: 2),
                new AgentTicketCount(data.AgentB.Id, "Bea Agent", Open: 1, Resolved: 1),
                new AgentTicketCount(null, TicketMetrics.UnassignedLabel, Open: 1, Resolved: 0)
            },
            dashboard.TicketsByAgent);
    }

    private async Task<DashboardResponse> GetDashboardAsync()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);
        return await client.GetJsonAsync<DashboardResponse>("/api/dashboard");
    }
}
