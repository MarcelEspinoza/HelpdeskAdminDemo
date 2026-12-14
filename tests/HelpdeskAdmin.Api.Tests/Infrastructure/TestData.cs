using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace HelpdeskAdmin.Api.Tests.Infrastructure;

public sealed class TestData
{
    public const string Password = "Passw0rd!";
    public const string AdminEmail = "admin@test.local";
    public const string AgentAEmail = "agent.a@test.local";
    public const string AgentBEmail = "agent.b@test.local";
    public const string InactiveEmail = "inactive@test.local";

    public TestData(DateTime now)
    {
        Now = now;
    }

    public DateTime Now { get; }

    public User Admin { get; private set; } = null!;

    public User AgentA { get; private set; } = null!;

    public User AgentB { get; private set; } = null!;

    public User InactiveAgent { get; private set; } = null!;

    public Customer Northwind { get; private set; } = null!;

    public Customer Globex { get; private set; } = null!;

    public void Seed(HelpdeskDbContext db, IPasswordHasher<User> passwordHasher)
    {
        Admin = CreateUser("Ada Admin", AdminEmail, UserRole.Admin, isActive: true, passwordHasher);
        AgentA = CreateUser("Alan Agent", AgentAEmail, UserRole.Agent, isActive: true, passwordHasher);
        AgentB = CreateUser("Bea Agent", AgentBEmail, UserRole.Agent, isActive: true, passwordHasher);
        InactiveAgent = CreateUser("Ian Inactive", InactiveEmail, UserRole.Agent, isActive: false, passwordHasher);

        Northwind = new Customer { Name = "Nora North", Company = "Northwind Traders", Email = "nora@example.com", CreatedAt = Now.AddDays(-200) };
        Globex = new Customer { Name = "Gary Globe", Company = "Globex Corporation", Email = "gary@example.com", CreatedAt = Now.AddDays(-150) };

        db.Users.AddRange(Admin, AgentA, AgentB, InactiveAgent);
        db.Customers.AddRange(Northwind, Globex);
        db.Tickets.AddRange(
            OpenTicket("VPN connection drops every hour", TicketPriority.Urgent, Now.AddHours(-2), Northwind, assignee: null),
            OpenTicket("Office printer is offline", TicketPriority.Low, Now.AddDays(-6), Globex, AgentA),
            InProgressTicket("Cannot export the sales report", TicketPriority.High, Now.AddDays(-2), Northwind, AgentA),
            InProgressTicket("Billing address must be updated", TicketPriority.Medium, Now.AddDays(-1), Globex, AgentB),
            ResolvedTicket("Password reset email never arrives", TicketPriority.High, Now.AddDays(-5), TimeSpan.FromHours(10), Northwind, AgentA),
            ResolvedTicket("Dashboard loads very slowly", TicketPriority.Urgent, Now.AddDays(-3), TimeSpan.FromHours(12), Globex, AgentB),
            ResolvedTicket("Data import stuck at 90 percent", TicketPriority.Medium, Now.AddDays(-20), TimeSpan.FromHours(30), Northwind, AgentA, close: true),
            ResolvedTicket("Question about the data migration", TicketPriority.Medium, Now.AddDays(-45), TimeSpan.FromHours(20), Globex, AgentB));

        db.SaveChanges();
    }

    private User CreateUser(string fullName, string email, UserRole role, bool isActive, IPasswordHasher<User> passwordHasher)
    {
        var user = new User { FullName = fullName, Email = email, Role = role, IsActive = isActive, CreatedAt = Now.AddDays(-365) };
        user.PasswordHash = passwordHasher.HashPassword(user, Password);
        return user;
    }

    private static Ticket OpenTicket(string title, TicketPriority priority, DateTime createdAt, Customer customer, User? assignee)
    {
        var ticket = Ticket.Create(title, $"{title}. Reported by the customer.", priority, 0, createdAt);
        ticket.Customer = customer;
        ticket.Assignee = assignee;
        return ticket;
    }

    private static Ticket InProgressTicket(string title, TicketPriority priority, DateTime createdAt, Customer customer, User assignee)
    {
        var ticket = OpenTicket(title, priority, createdAt, customer, assignee);
        ticket.ChangeStatus(TicketStatus.InProgress, createdAt.AddHours(1));
        return ticket;
    }

    private static Ticket ResolvedTicket(
        string title,
        TicketPriority priority,
        DateTime createdAt,
        TimeSpan resolutionTime,
        Customer customer,
        User assignee,
        bool close = false)
    {
        var ticket = OpenTicket(title, priority, createdAt, customer, assignee);
        var resolvedAt = createdAt + resolutionTime;
        ticket.ChangeStatus(TicketStatus.Resolved, resolvedAt);
        if (close)
        {
            ticket.ChangeStatus(TicketStatus.Closed, resolvedAt.AddDays(2));
        }

        return ticket;
    }
}
