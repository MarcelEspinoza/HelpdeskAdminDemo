namespace HelpdeskAdmin.Api.Domain;

public static class SlaPolicy
{
    public static TimeSpan ResolutionTargetFor(TicketPriority priority) => priority switch
    {
        TicketPriority.Urgent => TimeSpan.FromHours(8),
        TicketPriority.High => TimeSpan.FromHours(24),
        TicketPriority.Medium => TimeSpan.FromHours(72),
        TicketPriority.Low => TimeSpan.FromHours(120),
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Unknown ticket priority.")
    };

    public static DateTime DueDateFor(TicketPriority priority, DateTime createdAt) =>
        createdAt + ResolutionTargetFor(priority);

    public static bool IsBreached(DateTime dueAt, DateTime? resolvedAt, DateTime now) =>
        (resolvedAt ?? now) > dueAt;
}
