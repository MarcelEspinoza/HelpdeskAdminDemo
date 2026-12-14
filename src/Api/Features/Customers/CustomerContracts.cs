using HelpdeskAdmin.Api.Infrastructure.Querying;

namespace HelpdeskAdmin.Api.Features.Customers;

public sealed record CustomerListQuery : PageQuery;

public sealed record CustomerListItem
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string Company { get; init; }
    public required string Email { get; init; }
    public string? Country { get; init; }
    public required int OpenTickets { get; init; }
    public required int TotalTickets { get; init; }
    public DateTime? LastTicketAt { get; init; }
}

public sealed record CustomerDetails(
    int Id,
    string Name,
    string Company,
    string Email,
    string? Phone,
    string? Country,
    DateTime CreatedAt,
    int OpenTickets,
    int ResolvedTickets,
    int TotalTickets);
