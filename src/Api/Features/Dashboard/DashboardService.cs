using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskAdmin.Api.Features.Dashboard;

public sealed class DashboardService(HelpdeskDbContext db, TimeProvider clock)
{
    public const int PeriodDays = 30;
    private static readonly TimeSpan RecentResolutionWindow = TimeSpan.FromDays(7);

    public async Task<DashboardResponse> GetAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var firstDay = today.AddDays(-(PeriodDays - 1));
        var periodStart = firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var openTickets = await CountByStatusAsync(TicketStatus.Open, cancellationToken);
        var inProgressTickets = await CountByStatusAsync(TicketStatus.InProgress, cancellationToken);
        var snapshots = await LoadSnapshotsTouchingPeriodAsync(periodStart, cancellationToken);
        var agentNames = await db.Users.AsNoTracking().ToDictionaryAsync(user => user.Id, user => user.FullName, cancellationToken);

        var createdInPeriod = snapshots.Where(ticket => ticket.CreatedAt >= periodStart).ToList();

        var kpis = new DashboardKpis(
            openTickets,
            inProgressTickets,
            TicketMetrics.CountResolvedSince(snapshots, now - RecentResolutionWindow),
            TicketMetrics.AverageResolutionHours(snapshots, periodStart),
            TicketMetrics.CountSlaBreaches(createdInPeriod, now));

        return new DashboardResponse(
            now,
            PeriodDays,
            kpis,
            TicketMetrics.CountCreatedPerDay(createdInPeriod, firstDay, today),
            TicketMetrics.CountByPriority(createdInPeriod),
            TicketMetrics.CountByAgent(createdInPeriod, agentNames));
    }

    private Task<int> CountByStatusAsync(TicketStatus status, CancellationToken cancellationToken) =>
        db.Tickets.CountAsync(ticket => ticket.Status == status, cancellationToken);

    private Task<List<TicketSnapshot>> LoadSnapshotsTouchingPeriodAsync(DateTime periodStart, CancellationToken cancellationToken) =>
        db.Tickets
            .AsNoTracking()
            .Where(ticket => ticket.CreatedAt >= periodStart || ticket.ResolvedAt >= periodStart)
            .Select(ticket => new TicketSnapshot(ticket.CreatedAt, ticket.DueAt, ticket.ResolvedAt, ticket.Priority, ticket.AssigneeId))
            .ToListAsync(cancellationToken);
}
