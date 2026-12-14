using System.ComponentModel.DataAnnotations;
using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Querying;

namespace HelpdeskAdmin.Api.Features.Tickets;

public sealed record TicketListQuery : PageQuery
{
    public TicketStatus? Status { get; init; }

    public TicketPriority? Priority { get; init; }

    [Range(1, int.MaxValue)]
    public int? AssigneeId { get; init; }

    public bool Unassigned { get; init; }

    [Range(1, int.MaxValue)]
    public int? CustomerId { get; init; }
}

public sealed record TicketListItem(
    int Id,
    string Title,
    TicketStatus Status,
    TicketPriority Priority,
    int CustomerId,
    string CustomerName,
    string CustomerCompany,
    int? AssigneeId,
    string? AssigneeName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime DueAt,
    DateTime? ResolvedAt,
    bool SlaBreached);

public sealed record TicketDetails(
    int Id,
    string Title,
    string Description,
    TicketStatus Status,
    TicketPriority Priority,
    TicketCustomer Customer,
    TicketAssignee? Assignee,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime DueAt,
    DateTime? ResolvedAt,
    bool SlaBreached,
    IReadOnlyList<TicketCommentResponse> Comments);

public sealed record TicketCustomer(int Id, string Name, string Company, string Email);

public sealed record TicketAssignee(int Id, string FullName);

public sealed record TicketCommentResponse(
    int Id,
    TicketCommentKind Kind,
    string Body,
    int AuthorId,
    string AuthorName,
    DateTime CreatedAt);

public sealed record SaveTicketRequest
{
    [Required, StringLength(150, MinimumLength = 5)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(4000, MinimumLength = 10)]
    public string Description { get; init; } = string.Empty;

    [Required]
    public TicketPriority? Priority { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "A customer must be selected.")]
    public int CustomerId { get; init; }

    [Range(1, int.MaxValue)]
    public int? AssigneeId { get; init; }
}

public sealed record ChangeTicketStatusRequest
{
    [Required]
    public TicketStatus? Status { get; init; }
}

public sealed record AssignTicketRequest
{
    [Range(1, int.MaxValue)]
    public int? AssigneeId { get; init; }
}

public sealed record AddCommentRequest
{
    [Required, StringLength(2000, MinimumLength = 2)]
    public string Body { get; init; } = string.Empty;
}
