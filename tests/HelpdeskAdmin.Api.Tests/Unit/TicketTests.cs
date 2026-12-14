using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Tests.Unit;

public sealed class TicketTests
{
    private static readonly DateTime CreatedAt = new(2025, 3, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_ticket_is_open_and_due_according_to_its_priority()
    {
        var ticket = NewTicket(TicketPriority.High);

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal(CreatedAt.AddHours(24), ticket.DueAt);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void Resolving_records_the_resolution_time()
    {
        var ticket = NewTicket(TicketPriority.High);
        var resolvedAt = CreatedAt.AddHours(5);

        ticket.ChangeStatus(TicketStatus.Resolved, resolvedAt);

        Assert.Equal(resolvedAt, ticket.ResolvedAt);
        Assert.Equal(resolvedAt, ticket.UpdatedAt);
    }

    [Fact]
    public void Closing_a_resolved_ticket_keeps_the_original_resolution_time()
    {
        var ticket = NewTicket(TicketPriority.High);
        var resolvedAt = CreatedAt.AddHours(5);
        ticket.ChangeStatus(TicketStatus.Resolved, resolvedAt);

        ticket.ChangeStatus(TicketStatus.Closed, resolvedAt.AddDays(2));

        Assert.Equal(resolvedAt, ticket.ResolvedAt);
    }

    [Fact]
    public void Reopening_clears_the_resolution_time()
    {
        var ticket = NewTicket(TicketPriority.High);
        ticket.ChangeStatus(TicketStatus.Resolved, CreatedAt.AddHours(5));

        ticket.ChangeStatus(TicketStatus.InProgress, CreatedAt.AddHours(6));

        Assert.Null(ticket.ResolvedAt);
        Assert.False(ticket.IsResolved);
    }

    [Fact]
    public void Changing_priority_recalculates_the_due_date_from_creation_time()
    {
        var ticket = NewTicket(TicketPriority.Low);

        ticket.ChangePriority(TicketPriority.Urgent, CreatedAt.AddHours(1));

        Assert.Equal(CreatedAt.AddHours(8), ticket.DueAt);
    }

    private static Ticket NewTicket(TicketPriority priority) =>
        Ticket.Create("Printer offline", "The office printer does not respond.", priority, customerId: 1, CreatedAt);
}
