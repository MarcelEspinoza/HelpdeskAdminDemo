using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Features.Tickets;

public static class TicketTimelineMessages
{
    public static string DescribeStatus(TicketStatus status) => status switch
    {
        TicketStatus.Open => "Open",
        TicketStatus.InProgress => "In progress",
        TicketStatus.Resolved => "Resolved",
        TicketStatus.Closed => "Closed",
        _ => status.ToString()
    };

    public static string StatusChanged(TicketStatus from, TicketStatus to) =>
        $"Status changed from {DescribeStatus(from)} to {DescribeStatus(to)}.";

    public static string AssignedTo(string? assigneeName) =>
        assigneeName is null ? "Ticket unassigned." : $"Ticket assigned to {assigneeName}.";
}
