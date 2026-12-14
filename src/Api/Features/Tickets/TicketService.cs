using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Errors;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using HelpdeskAdmin.Api.Infrastructure.Querying;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskAdmin.Api.Features.Tickets;

public sealed class TicketService(HelpdeskDbContext db, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<PagedResult<TicketListItem>> ListAsync(TicketListQuery query, CancellationToken cancellationToken)
    {
        var now = Now;
        var page = await db.Tickets
            .AsNoTracking()
            .ApplyFilters(query)
            .ApplySorting(query)
            .Select(ticket => new
            {
                ticket.Id,
                ticket.Title,
                ticket.Status,
                ticket.Priority,
                ticket.CustomerId,
                CustomerName = ticket.Customer.Name,
                CustomerCompany = ticket.Customer.Company,
                ticket.AssigneeId,
                AssigneeName = ticket.Assignee != null ? ticket.Assignee.FullName : null,
                ticket.CreatedAt,
                ticket.UpdatedAt,
                ticket.DueAt,
                ticket.ResolvedAt
            })
            .ToPagedResultAsync(query, cancellationToken);

        return page.Map(row => new TicketListItem(
            row.Id,
            row.Title,
            row.Status,
            row.Priority,
            row.CustomerId,
            row.CustomerName,
            row.CustomerCompany,
            row.AssigneeId,
            row.AssigneeName,
            row.CreatedAt,
            row.UpdatedAt,
            row.DueAt,
            row.ResolvedAt,
            SlaPolicy.IsBreached(row.DueAt, row.ResolvedAt, now)));
    }

    public async Task<TicketDetails> GetAsync(int ticketId, CancellationToken cancellationToken)
    {
        var now = Now;
        var ticket = await db.Tickets
            .AsNoTracking()
            .Where(candidate => candidate.Id == ticketId)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.Title,
                candidate.Description,
                candidate.Status,
                candidate.Priority,
                Customer = new TicketCustomer(candidate.Customer.Id, candidate.Customer.Name, candidate.Customer.Company, candidate.Customer.Email),
                Assignee = candidate.Assignee != null ? new TicketAssignee(candidate.Assignee.Id, candidate.Assignee.FullName) : null,
                candidate.CreatedAt,
                candidate.UpdatedAt,
                candidate.DueAt,
                candidate.ResolvedAt,
                Comments = candidate.Comments
                    .OrderBy(comment => comment.CreatedAt)
                    .ThenBy(comment => comment.Id)
                    .Select(comment => new TicketCommentResponse(
                        comment.Id,
                        comment.Kind,
                        comment.Body,
                        comment.AuthorId,
                        comment.Author.FullName,
                        comment.CreatedAt))
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Ticket", ticketId);

        return new TicketDetails(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.Status,
            ticket.Priority,
            ticket.Customer,
            ticket.Assignee,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.DueAt,
            ticket.ResolvedAt,
            SlaPolicy.IsBreached(ticket.DueAt, ticket.ResolvedAt, now),
            ticket.Comments);
    }

    public async Task<TicketDetails> CreateAsync(SaveTicketRequest request, int actorId, CancellationToken cancellationToken)
    {
        await EnsureCustomerExistsAsync(request.CustomerId, cancellationToken);
        var assignee = await FindAssignableUserAsync(request.AssigneeId, cancellationToken);

        var now = Now;
        var ticket = Ticket.Create(request.Title.Trim(), request.Description.Trim(), request.Priority!.Value, request.CustomerId, now);
        if (assignee is not null)
        {
            ticket.AssigneeId = assignee.Id;
            AddTimelineEntry(ticket, actorId, TicketCommentKind.Assignment, TicketTimelineMessages.AssignedTo(assignee.FullName), now);
        }

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketDetails> UpdateAsync(int ticketId, SaveTicketRequest request, int actorId, CancellationToken cancellationToken)
    {
        var ticket = await FindTicketAsync(ticketId, cancellationToken);
        await EnsureCustomerExistsAsync(request.CustomerId, cancellationToken);
        var assignee = await FindAssignableUserAsync(request.AssigneeId, cancellationToken);

        var now = Now;
        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description.Trim();
        ticket.CustomerId = request.CustomerId;
        ticket.ChangePriority(request.Priority!.Value, now);
        ApplyAssignment(ticket, assignee, actorId, now);
        ticket.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketDetails> ChangeStatusAsync(int ticketId, TicketStatus status, int actorId, CancellationToken cancellationToken)
    {
        var ticket = await FindTicketAsync(ticketId, cancellationToken);
        if (ticket.Status != status)
        {
            var now = Now;
            var previousStatus = ticket.Status;
            ticket.ChangeStatus(status, now);
            AddTimelineEntry(ticket, actorId, TicketCommentKind.StatusChange, TicketTimelineMessages.StatusChanged(previousStatus, status), now);
            await db.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketDetails> AssignAsync(int ticketId, int? assigneeId, int actorId, CancellationToken cancellationToken)
    {
        var ticket = await FindTicketAsync(ticketId, cancellationToken);
        var assignee = await FindAssignableUserAsync(assigneeId, cancellationToken);

        if (ApplyAssignment(ticket, assignee, actorId, Now))
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketCommentResponse> AddCommentAsync(int ticketId, string body, int actorId, CancellationToken cancellationToken)
    {
        var ticket = await FindTicketAsync(ticketId, cancellationToken);
        var now = Now;
        var comment = AddTimelineEntry(ticket, actorId, TicketCommentKind.Comment, body.Trim(), now);

        await db.SaveChangesAsync(cancellationToken);

        var authorName = await db.Users
            .Where(user => user.Id == actorId)
            .Select(user => user.FullName)
            .SingleAsync(cancellationToken);

        return new TicketCommentResponse(comment.Id, comment.Kind, comment.Body, actorId, authorName, comment.CreatedAt);
    }

    private bool ApplyAssignment(Ticket ticket, User? assignee, int actorId, DateTime now)
    {
        if (ticket.AssigneeId == assignee?.Id)
        {
            return false;
        }

        ticket.AssigneeId = assignee?.Id;
        AddTimelineEntry(ticket, actorId, TicketCommentKind.Assignment, TicketTimelineMessages.AssignedTo(assignee?.FullName), now);
        return true;
    }

    private static TicketComment AddTimelineEntry(Ticket ticket, int actorId, TicketCommentKind kind, string body, DateTime now)
    {
        var comment = new TicketComment
        {
            AuthorId = actorId,
            Kind = kind,
            Body = body,
            CreatedAt = now
        };

        ticket.Comments.Add(comment);
        ticket.UpdatedAt = now;
        return comment;
    }

    private async Task<Ticket> FindTicketAsync(int ticketId, CancellationToken cancellationToken) =>
        await db.Tickets.SingleOrDefaultAsync(ticket => ticket.Id == ticketId, cancellationToken)
        ?? throw new NotFoundException("Ticket", ticketId);

    private async Task EnsureCustomerExistsAsync(int customerId, CancellationToken cancellationToken)
    {
        if (!await db.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            throw new RequestValidationException(nameof(SaveTicketRequest.CustomerId), "The selected customer does not exist.");
        }
    }

    private async Task<User?> FindAssignableUserAsync(int? assigneeId, CancellationToken cancellationToken)
    {
        if (assigneeId is null)
        {
            return null;
        }

        return await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == assigneeId && user.IsActive, cancellationToken)
            ?? throw new RequestValidationException(nameof(SaveTicketRequest.AssigneeId), "The assignee must be an active user.");
    }
}
