using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Features.Dashboard;

public sealed record TicketSnapshot(
    DateTime CreatedAt,
    DateTime DueAt,
    DateTime? ResolvedAt,
    TicketPriority Priority,
    int? AssigneeId)
{
    public bool IsResolved => ResolvedAt.HasValue;
}

public static class TicketMetrics
{
    public const string UnassignedLabel = "Unassigned";

    public static int CountResolvedSince(IEnumerable<TicketSnapshot> tickets, DateTime since) =>
        tickets.Count(ticket => ticket.ResolvedAt >= since);

    public static double? AverageResolutionHours(IEnumerable<TicketSnapshot> tickets, DateTime resolvedSince)
    {
        var resolutionHours = tickets
            .Where(ticket => ticket.ResolvedAt >= resolvedSince)
            .Select(ticket => (ticket.ResolvedAt!.Value - ticket.CreatedAt).TotalHours)
            .ToList();

        return resolutionHours.Count == 0 ? null : Math.Round(resolutionHours.Average(), 1);
    }

    public static int CountSlaBreaches(IEnumerable<TicketSnapshot> tickets, DateTime now) =>
        tickets.Count(ticket => SlaPolicy.IsBreached(ticket.DueAt, ticket.ResolvedAt, now));

    public static IReadOnlyList<DailyTicketCount> CountCreatedPerDay(
        IEnumerable<TicketSnapshot> tickets,
        DateOnly firstDay,
        DateOnly lastDay)
    {
        var countsByDay = tickets
            .GroupBy(ticket => DateOnly.FromDateTime(ticket.CreatedAt))
            .ToDictionary(group => group.Key, group => group.Count());

        var dayCount = lastDay.DayNumber - firstDay.DayNumber + 1;
        return Enumerable.Range(0, Math.Max(dayCount, 0))
            .Select(firstDay.AddDays)
            .Select(day => new DailyTicketCount(day, countsByDay.GetValueOrDefault(day)))
            .ToList();
    }

    public static IReadOnlyList<PriorityTicketCount> CountByPriority(IEnumerable<TicketSnapshot> tickets)
    {
        var countsByPriority = tickets
            .GroupBy(ticket => ticket.Priority)
            .ToDictionary(group => group.Key, group => group.Count());

        return Enum.GetValues<TicketPriority>()
            .Select(priority => new PriorityTicketCount(priority, countsByPriority.GetValueOrDefault(priority)))
            .ToList();
    }

    public static IReadOnlyList<AgentTicketCount> CountByAgent(
        IEnumerable<TicketSnapshot> tickets,
        IReadOnlyDictionary<int, string> agentNames)
    {
        return tickets
            .GroupBy(ticket => ticket.AssigneeId)
            .Select(group => new AgentTicketCount(
                group.Key,
                ResolveAgentName(group.Key, agentNames),
                group.Count(ticket => !ticket.IsResolved),
                group.Count(ticket => ticket.IsResolved)))
            .OrderBy(workload => workload.AgentId is null)
            .ThenByDescending(workload => workload.Open + workload.Resolved)
            .ThenBy(workload => workload.AgentName, StringComparer.Ordinal)
            .ToList();
    }

    private static string ResolveAgentName(int? agentId, IReadOnlyDictionary<int, string> agentNames) =>
        agentId is { } id && agentNames.TryGetValue(id, out var name) ? name : UnassignedLabel;
}
