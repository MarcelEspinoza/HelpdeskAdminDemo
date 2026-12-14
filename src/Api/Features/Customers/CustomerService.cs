using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Errors;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using HelpdeskAdmin.Api.Infrastructure.Querying;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskAdmin.Api.Features.Customers;

public sealed class CustomerService(HelpdeskDbContext db)
{
    public Task<PagedResult<CustomerListItem>> ListAsync(CustomerListQuery query, CancellationToken cancellationToken)
    {
        var customers = db.Customers.AsNoTracking();

        if (query.NormalizedSearch is { } search)
        {
            var pattern = LikePattern.Contains(search);
            var escape = LikePattern.EscapeCharacter;
            customers = customers.Where(customer =>
                EF.Functions.Like(customer.Name, pattern, escape) ||
                EF.Functions.Like(customer.Company, pattern, escape) ||
                EF.Functions.Like(customer.Email, pattern, escape));
        }

        var items = customers.Select(customer => new CustomerListItem
        {
            Id = customer.Id,
            Name = customer.Name,
            Company = customer.Company,
            Email = customer.Email,
            Country = customer.Country,
            OpenTickets = customer.Tickets.Count(ticket => ticket.Status == TicketStatus.Open || ticket.Status == TicketStatus.InProgress),
            TotalTickets = customer.Tickets.Count(),
            LastTicketAt = customer.Tickets.Max(ticket => (DateTime?)ticket.CreatedAt)
        });

        return ApplySorting(items, query).ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<CustomerDetails> GetAsync(int customerId, CancellationToken cancellationToken) =>
        await db.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == customerId)
            .Select(customer => new CustomerDetails(
                customer.Id,
                customer.Name,
                customer.Company,
                customer.Email,
                customer.Phone,
                customer.Country,
                customer.CreatedAt,
                customer.Tickets.Count(ticket => ticket.Status == TicketStatus.Open || ticket.Status == TicketStatus.InProgress),
                customer.Tickets.Count(ticket => ticket.Status == TicketStatus.Resolved || ticket.Status == TicketStatus.Closed),
                customer.Tickets.Count()))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Customer", customerId);

    private static IOrderedQueryable<CustomerListItem> ApplySorting(IQueryable<CustomerListItem> customers, CustomerListQuery query)
    {
        var sortBy = query.NormalizedSortBy ?? "name";
        var descending = query.IsDescendingOr(defaultDescending: false);

        var ordered = sortBy switch
        {
            "company" => customers.OrderByDirection(customer => customer.Company, descending),
            "email" => customers.OrderByDirection(customer => customer.Email, descending),
            "country" => customers.OrderByDirection(customer => customer.Country, descending),
            "opentickets" => customers.OrderByDirection(customer => customer.OpenTickets, descending),
            "totaltickets" => customers.OrderByDirection(customer => customer.TotalTickets, descending),
            "lastticketat" => customers.OrderByDirection(customer => customer.LastTicketAt, descending),
            _ => customers.OrderByDirection(customer => customer.Name, descending)
        };

        return ordered.ThenBy(customer => customer.Id);
    }
}
