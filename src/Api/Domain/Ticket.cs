namespace HelpdeskAdmin.Api.Domain;

public sealed class Ticket
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public TicketStatus Status { get; private set; } = TicketStatus.Open;
    public TicketPriority Priority { get; private set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int? AssigneeId { get; set; }
    public User? Assignee { get; set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime DueAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public ICollection<TicketComment> Comments { get; } = new List<TicketComment>();

    public bool IsResolved => IsResolvedStatus(Status);

    public static Ticket Create(string title, string description, TicketPriority priority, int customerId, DateTime createdAt)
    {
        return new Ticket
        {
            Title = title,
            Description = description,
            Priority = priority,
            CustomerId = customerId,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
            DueAt = SlaPolicy.DueDateFor(priority, createdAt)
        };
    }

    public void ChangePriority(TicketPriority priority, DateTime now)
    {
        if (Priority == priority)
        {
            return;
        }

        Priority = priority;
        DueAt = SlaPolicy.DueDateFor(priority, CreatedAt);
        UpdatedAt = now;
    }

    public void ChangeStatus(TicketStatus status, DateTime now)
    {
        if (Status == status)
        {
            return;
        }

        ResolvedAt = IsResolvedStatus(status) ? ResolvedAt ?? now : null;
        Status = status;
        UpdatedAt = now;
    }

    public bool IsSlaBreached(DateTime now) => SlaPolicy.IsBreached(DueAt, ResolvedAt, now);

    public static bool IsResolvedStatus(TicketStatus status) =>
        status is TicketStatus.Resolved or TicketStatus.Closed;
}
