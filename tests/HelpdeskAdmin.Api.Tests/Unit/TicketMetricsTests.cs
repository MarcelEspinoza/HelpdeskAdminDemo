using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Dashboard;

namespace HelpdeskAdmin.Api.Tests.Unit;

public sealed class TicketMetricsTests
{
    private static readonly DateTime Now = new(2025, 3, 31, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Average_resolution_time_only_considers_tickets_resolved_in_the_period()
    {
        TicketSnapshot[] tickets =
        [
            Resolved(createdAt: Now.AddDays(-3), resolutionHours: 4),
            Resolved(createdAt: Now.AddDays(-2), resolutionHours: 10),
            Resolved(createdAt: Now.AddDays(-40), resolutionHours: 100),
            Unresolved(createdAt: Now.AddDays(-1))
        ];

        var average = TicketMetrics.AverageResolutionHours(tickets, resolvedSince: Now.AddDays(-30));

        Assert.Equal(7, average);
    }

    [Fact]
    public void Average_resolution_time_is_null_without_resolved_tickets()
    {
        var average = TicketMetrics.AverageResolutionHours([Unresolved(Now.AddDays(-1))], Now.AddDays(-30));

        Assert.Null(average);
    }

    [Fact]
    public void Average_resolution_time_is_rounded_to_one_decimal()
    {
        TicketSnapshot[] tickets =
        [
            Resolved(Now.AddDays(-3), resolutionHours: 1),
            Resolved(Now.AddDays(-3), resolutionHours: 1),
            Resolved(Now.AddDays(-3), resolutionHours: 2)
        ];

        Assert.Equal(1.3, TicketMetrics.AverageResolutionHours(tickets, Now.AddDays(-30)));
    }

    [Fact]
    public void Sla_breaches_count_open_overdue_and_late_resolved_tickets()
    {
        TicketSnapshot[] tickets =
        [
            Unresolved(Now.AddHours(-9), TicketPriority.Urgent),
            Unresolved(Now.AddHours(-2), TicketPriority.Urgent),
            Resolved(Now.AddDays(-2), resolutionHours: 30, TicketPriority.High),
            Resolved(Now.AddDays(-2), resolutionHours: 20, TicketPriority.High)
        ];

        Assert.Equal(2, TicketMetrics.CountSlaBreaches(tickets, Now));
    }

    [Fact]
    public void Tickets_created_per_day_includes_days_without_tickets()
    {
        var today = DateOnly.FromDateTime(Now);
        TicketSnapshot[] tickets =
        [
            Unresolved(Now),
            Unresolved(Now.AddHours(-1)),
            Unresolved(Now.AddDays(-2))
        ];

        var perDay = TicketMetrics.CountCreatedPerDay(tickets, today.AddDays(-3), today);

        Assert.Equal(
            new[]
            {
                new DailyTicketCount(today.AddDays(-3), 0),
                new DailyTicketCount(today.AddDays(-2), 1),
                new DailyTicketCount(today.AddDays(-1), 0),
                new DailyTicketCount(today, 2)
            },
            perDay);
    }

    [Fact]
    public void Tickets_by_priority_reports_every_priority()
    {
        var byPriority = TicketMetrics.CountByPriority([Unresolved(Now, TicketPriority.High), Unresolved(Now, TicketPriority.High)]);

        Assert.Equal(Enum.GetValues<TicketPriority>().Length, byPriority.Count);
        Assert.Equal(2, byPriority.Single(item => item.Priority == TicketPriority.High).Count);
        Assert.Equal(0, byPriority.Single(item => item.Priority == TicketPriority.Low).Count);
    }

    [Fact]
    public void Tickets_by_agent_orders_by_workload_and_lists_unassigned_last()
    {
        var agentNames = new Dictionary<int, string> { [1] = "Alan", [2] = "Bea" };
        TicketSnapshot[] tickets =
        [
            Unresolved(Now, assigneeId: null),
            Unresolved(Now, assigneeId: null),
            Unresolved(Now, assigneeId: null),
            Unresolved(Now, assigneeId: 1),
            Unresolved(Now, assigneeId: 2),
            Resolved(Now.AddDays(-1), resolutionHours: 2, assigneeId: 2)
        ];

        var byAgent = TicketMetrics.CountByAgent(tickets, agentNames);

        Assert.Equal(
            new[]
            {
                new AgentTicketCount(2, "Bea", Open: 1, Resolved: 1),
                new AgentTicketCount(1, "Alan", Open: 1, Resolved: 0),
                new AgentTicketCount(null, TicketMetrics.UnassignedLabel, Open: 3, Resolved: 0)
            },
            byAgent);
    }

    private static TicketSnapshot Unresolved(DateTime createdAt, TicketPriority priority = TicketPriority.Medium, int? assigneeId = null) =>
        new(createdAt, SlaPolicy.DueDateFor(priority, createdAt), null, priority, assigneeId);

    private static TicketSnapshot Resolved(
        DateTime createdAt,
        double resolutionHours,
        TicketPriority priority = TicketPriority.Medium,
        int? assigneeId = null) =>
        new(createdAt, SlaPolicy.DueDateFor(priority, createdAt), createdAt.AddHours(resolutionHours), priority, assigneeId);
}
