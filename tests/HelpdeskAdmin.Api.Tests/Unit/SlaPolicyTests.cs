using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Tests.Unit;

public sealed class SlaPolicyTests
{
    private static readonly DateTime CreatedAt = new(2025, 3, 10, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(TicketPriority.Urgent, 8)]
    [InlineData(TicketPriority.High, 24)]
    [InlineData(TicketPriority.Medium, 72)]
    [InlineData(TicketPriority.Low, 120)]
    public void Due_date_is_creation_time_plus_the_priority_target(TicketPriority priority, int expectedHours)
    {
        var dueAt = SlaPolicy.DueDateFor(priority, CreatedAt);

        Assert.Equal(CreatedAt.AddHours(expectedHours), dueAt);
    }

    [Fact]
    public void Unresolved_ticket_past_its_due_date_is_breached()
    {
        var dueAt = CreatedAt.AddHours(8);

        Assert.True(SlaPolicy.IsBreached(dueAt, resolvedAt: null, now: dueAt.AddMinutes(1)));
    }

    [Fact]
    public void Unresolved_ticket_before_its_due_date_is_not_breached()
    {
        var dueAt = CreatedAt.AddHours(8);

        Assert.False(SlaPolicy.IsBreached(dueAt, resolvedAt: null, now: dueAt.AddMinutes(-1)));
    }

    [Fact]
    public void Ticket_resolved_in_time_stays_within_sla_even_when_checked_later()
    {
        var dueAt = CreatedAt.AddHours(8);

        Assert.False(SlaPolicy.IsBreached(dueAt, resolvedAt: dueAt.AddHours(-1), now: dueAt.AddDays(10)));
    }

    [Fact]
    public void Ticket_resolved_after_its_due_date_is_breached()
    {
        var dueAt = CreatedAt.AddHours(8);

        Assert.True(SlaPolicy.IsBreached(dueAt, resolvedAt: dueAt.AddHours(1), now: dueAt.AddHours(2)));
    }
}
