using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Features.Dashboard;

public sealed record DashboardResponse(
    DateTime GeneratedAt,
    int PeriodDays,
    DashboardKpis Kpis,
    IReadOnlyList<DailyTicketCount> TicketsCreatedPerDay,
    IReadOnlyList<PriorityTicketCount> TicketsByPriority,
    IReadOnlyList<AgentTicketCount> TicketsByAgent);

public sealed record DashboardKpis(
    int OpenTickets,
    int InProgressTickets,
    int ResolvedLast7Days,
    double? AverageResolutionHours,
    int SlaBreaches);

public sealed record DailyTicketCount(DateOnly Date, int Count);

public sealed record PriorityTicketCount(TicketPriority Priority, int Count);

public sealed record AgentTicketCount(int? AgentId, string AgentName, int Open, int Resolved);
