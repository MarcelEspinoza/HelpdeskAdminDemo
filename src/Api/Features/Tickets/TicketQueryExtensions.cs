using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Querying;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskAdmin.Api.Features.Tickets;

internal static class TicketQueryExtensions
{
    public static IQueryable<Ticket> ApplyFilters(this IQueryable<Ticket> tickets, TicketListQuery query)
    {
        if (query.Status is { } status)
        {
            tickets = tickets.Where(ticket => ticket.Status == status);
        }

        if (query.Priority is { } priority)
        {
            tickets = tickets.Where(ticket => ticket.Priority == priority);
        }

        if (query.Unassigned)
        {
            tickets = tickets.Where(ticket => ticket.AssigneeId == null);
        }
        else if (query.AssigneeId is { } assigneeId)
        {
            tickets = tickets.Where(ticket => ticket.AssigneeId == assigneeId);
        }

        if (query.CustomerId is { } customerId)
        {
            tickets = tickets.Where(ticket => ticket.CustomerId == customerId);
        }

        return query.NormalizedSearch is { } search ? tickets.ApplySearch(search) : tickets;
    }

    public static IOrderedQueryable<Ticket> ApplySorting(this IQueryable<Ticket> tickets, TicketListQuery query)
    {
        var sortBy = query.NormalizedSortBy ?? "createdat";
        var descending = query.IsDescendingOr(defaultDescending: true);

        var ordered = sortBy switch
        {
            "id" => tickets.OrderByDirection(ticket => ticket.Id, descending),
            "title" => tickets.OrderByDirection(ticket => ticket.Title, descending),
            "status" => tickets.OrderByDirection(ticket => ticket.Status, descending),
            "priority" => tickets.OrderByDirection(ticket => ticket.Priority, descending),
            "customer" => tickets.OrderByDirection(ticket => ticket.Customer.Name, descending),
            "assignee" => tickets.OrderByDirection(ticket => ticket.Assignee!.FullName, descending),
            "updatedat" => tickets.OrderByDirection(ticket => ticket.UpdatedAt, descending),
            "dueat" => tickets.OrderByDirection(ticket => ticket.DueAt, descending),
            _ => tickets.OrderByDirection(ticket => ticket.CreatedAt, descending)
        };

        return ordered.ThenByDescending(ticket => ticket.Id);
    }

    private static IQueryable<Ticket> ApplySearch(this IQueryable<Ticket> tickets, string search)
    {
        var pattern = LikePattern.Contains(search);
        var escape = LikePattern.EscapeCharacter;

        if (TryParseTicketNumber(search, out var ticketId))
        {
            return tickets.Where(ticket =>
                ticket.Id == ticketId ||
                EF.Functions.Like(ticket.Title, pattern, escape) ||
                EF.Functions.Like(ticket.Customer.Name, pattern, escape) ||
                EF.Functions.Like(ticket.Customer.Company, pattern, escape));
        }

        return tickets.Where(ticket =>
            EF.Functions.Like(ticket.Title, pattern, escape) ||
            EF.Functions.Like(ticket.Customer.Name, pattern, escape) ||
            EF.Functions.Like(ticket.Customer.Company, pattern, escape));
    }

    private static bool TryParseTicketNumber(string search, out int ticketId) =>
        int.TryParse(search.TrimStart('#'), out ticketId) && ticketId > 0;
}
