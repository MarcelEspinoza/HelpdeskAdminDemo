using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Errors;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskAdmin.Api.Features.Users;

public sealed class UserService(HelpdeskDbContext db, IPasswordHasher<User> passwordHasher, TimeProvider clock)
{
    public Task<List<UserListItem>> ListAsync(CancellationToken cancellationToken) =>
        db.Users
            .AsNoTracking()
            .OrderBy(user => user.FullName)
            .Select(user => new UserListItem(
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.IsActive,
                user.CreatedAt,
                user.AssignedTickets.Count(ticket => ticket.Status == TicketStatus.Open || ticket.Status == TicketStatus.InProgress)))
            .ToListAsync(cancellationToken);

    public Task<List<AgentSummary>> ListAssignableAsync(CancellationToken cancellationToken) =>
        db.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .OrderBy(user => user.FullName)
            .Select(user => new AgentSummary(user.Id, user.FullName, user.Role))
            .ToListAsync(cancellationToken);

    public async Task<UserListItem> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            throw new ConflictException($"A user with the email '{email}' already exists.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Role = request.Role!.Value,
            IsActive = true,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return ToListItem(user, openTickets: 0);
    }

    public async Task<UserListItem> ChangeStatusAsync(int userId, bool isActive, int actorId, CancellationToken cancellationToken)
    {
        if (userId == actorId && !isActive)
        {
            throw new ConflictException("You cannot deactivate your own account.");
        }

        var user = await FindUserAsync(userId, cancellationToken);
        user.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);

        return await GetListItemAsync(user, cancellationToken);
    }

    public async Task<UserListItem> ChangeRoleAsync(int userId, UserRole role, int actorId, CancellationToken cancellationToken)
    {
        if (userId == actorId)
        {
            throw new ConflictException("You cannot change your own role.");
        }

        var user = await FindUserAsync(userId, cancellationToken);
        user.Role = role;
        await db.SaveChangesAsync(cancellationToken);

        return await GetListItemAsync(user, cancellationToken);
    }

    private async Task<User> FindUserAsync(int userId, CancellationToken cancellationToken) =>
        await db.Users.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken)
        ?? throw new NotFoundException("User", userId);

    private async Task<UserListItem> GetListItemAsync(User user, CancellationToken cancellationToken)
    {
        var openTickets = await db.Tickets.CountAsync(
            ticket => ticket.AssigneeId == user.Id && (ticket.Status == TicketStatus.Open || ticket.Status == TicketStatus.InProgress),
            cancellationToken);

        return ToListItem(user, openTickets);
    }

    private static UserListItem ToListItem(User user, int openTickets) =>
        new(user.Id, user.FullName, user.Email, user.Role, user.IsActive, user.CreatedAt, openTickets);
}
