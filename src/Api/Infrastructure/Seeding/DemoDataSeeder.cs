using Bogus;
using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Tickets;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskAdmin.Api.Infrastructure.Seeding;

public sealed class DemoDataSeeder(
    HelpdeskDbContext db,
    IPasswordHasher<User> passwordHasher,
    TimeProvider clock,
    ILogger<DemoDataSeeder> logger)
{
    public const string DemoPassword = "Demo123!";
    public const string AdminEmail = "admin@demo.local";
    public const string AgentEmail = "agent@demo.local";

    private const int RandomSeed = 20261214;
    private const int CustomerCount = 40;
    private const int TicketCount = 300;
    private const int HistoryDays = 60;

    private static readonly string[] Countries =
        ["United States", "United Kingdom", "Germany", "Spain", "Canada", "Netherlands", "France", "Australia", "Ireland", "Portugal"];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Demo data already present, skipping seeding.");
            return;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var faker = new Faker("en") { Random = new Randomizer(RandomSeed) };

        var team = CreateTeam(now);
        var customers = CreateCustomers(faker, now);
        var tickets = Enumerable.Range(0, TicketCount)
            .Select(_ => new TicketSimulation(faker, team, customers, now).Run())
            .ToList();

        db.Users.AddRange(team.All);
        db.Customers.AddRange(customers);
        db.Tickets.AddRange(tickets);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {UserCount} users, {CustomerCount} customers and {TicketCount} tickets of demo data.",
            team.All.Count,
            customers.Count,
            tickets.Count);
    }

    private SupportTeam CreateTeam(DateTime now)
    {
        var admin = CreateUser("Alex Morgan", AdminEmail, UserRole.Admin, isActive: true, now.AddDays(-400));
        var agents = new[]
        {
            CreateUser("Jordan Lee", AgentEmail, UserRole.Agent, isActive: true, now.AddDays(-380)),
            CreateUser("Priya Shah", "priya.shah@demo.local", UserRole.Agent, isActive: true, now.AddDays(-300)),
            CreateUser("Diego Ramos", "diego.ramos@demo.local", UserRole.Agent, isActive: true, now.AddDays(-250)),
            CreateUser("Emma Novak", "emma.novak@demo.local", UserRole.Agent, isActive: true, now.AddDays(-120))
        };
        var formerAgent = CreateUser("Lucas Weber", "lucas.weber@demo.local", UserRole.Agent, isActive: false, now.AddDays(-500));

        return new SupportTeam(admin, agents, formerAgent);
    }

    private User CreateUser(string fullName, string email, UserRole role, bool isActive, DateTime createdAt)
    {
        var user = new User
        {
            FullName = fullName,
            Email = email,
            Role = role,
            IsActive = isActive,
            CreatedAt = createdAt
        };
        user.PasswordHash = passwordHasher.HashPassword(user, DemoPassword);
        return user;
    }

    private static List<Customer> CreateCustomers(Faker faker, DateTime now) =>
        Enumerable.Range(0, CustomerCount)
            .Select(_ =>
            {
                var firstName = faker.Name.FirstName();
                var lastName = faker.Name.LastName();
                return new Customer
                {
                    Name = $"{firstName} {lastName}",
                    Company = faker.Company.CompanyName(),
                    Email = faker.Internet.Email(firstName, lastName, "example.com").ToLowerInvariant(),
                    Phone = faker.Phone.PhoneNumber("+1 (###) ###-####"),
                    Country = faker.PickRandom(Countries),
                    CreatedAt = now.AddDays(-faker.Random.Int(HistoryDays + 10, 720))
                };
            })
            .ToList();

    private sealed record SupportTeam(User Admin, IList<User> Agents, User FormerAgent)
    {
        public IReadOnlyList<User> All => [Admin, .. Agents, FormerAgent];
    }

    private sealed class TicketSimulation(Faker faker, SupportTeam team, IList<Customer> customers, DateTime now)
    {
        private static readonly TicketPriority[] Priorities =
            [TicketPriority.Low, TicketPriority.Medium, TicketPriority.High, TicketPriority.Urgent];

        private static readonly float[] PriorityWeights = [0.3f, 0.4f, 0.2f, 0.1f];

        public Ticket Run()
        {
            var (title, description) = faker.PickRandom(DemoContent.TicketTemplates);
            var priority = faker.Random.WeightedRandom(Priorities, PriorityWeights);
            var createdAt = PickCreatedAt();

            var ticket = Ticket.Create(title, description, priority, 0, createdAt);
            ticket.Customer = faker.PickRandom(customers);

            var resolutionTime = SlaPolicy.ResolutionTargetFor(priority) * faker.Random.Double(0.1, 1.2);
            var resolvedAt = createdAt + resolutionTime;
            var staysInBacklog = faker.Random.Bool(0.08f);

            if (resolvedAt <= now && !staysInBacklog)
            {
                SimulateResolved(ticket, resolvedAt);
            }
            else
            {
                SimulateUnresolved(ticket);
            }

            return ticket;
        }

        private DateTime PickCreatedAt()
        {
            var day = PickDay();
            while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday && faker.Random.Bool(0.7f))
            {
                day = PickDay();
            }

            var createdAt = day.AddHours(faker.Random.Int(7, 18)).AddMinutes(faker.Random.Int(0, 59));
            return createdAt <= now ? createdAt : now.AddMinutes(-faker.Random.Int(5, 240));
        }

        private DateTime PickDay()
        {
            var daysAgo = (int)Math.Floor(HistoryDays * Math.Pow(faker.Random.Double(), 1.15));
            return now.Date.AddDays(-Math.Min(daysAgo, HistoryDays - 1));
        }

        private void SimulateResolved(Ticket ticket, DateTime resolvedAt)
        {
            var assignee = PickAssignee(ticket.CreatedAt);
            var assignedAt = Assign(ticket, assignee, resolvedAt);
            var startedAt = StartWork(ticket, assignee, assignedAt, resolvedAt);
            AddConversation(ticket, assignee, startedAt, resolvedAt);
            AddEntry(ticket, assignee, TicketCommentKind.Comment, faker.PickRandom(DemoContent.ResolutionNotes), resolvedAt.AddSeconds(-30));
            ChangeStatus(ticket, assignee, TicketStatus.Resolved, resolvedAt);

            var closedAt = resolvedAt.AddDays(faker.Random.Double(2, 4));
            if (closedAt <= now && faker.Random.Bool(0.6f))
            {
                ChangeStatus(ticket, assignee, TicketStatus.Closed, closedAt);
            }
        }

        private void SimulateUnresolved(Ticket ticket)
        {
            var age = now - ticket.CreatedAt;
            var isInProgress = age > TimeSpan.FromHours(4) && faker.Random.Bool(0.6f);
            var isUnassigned = !isInProgress && faker.Random.Bool(0.4f);
            if (isUnassigned)
            {
                return;
            }

            var assignee = PickAssignee(ticket.CreatedAt);
            var assignedAt = Assign(ticket, assignee, now);
            if (!isInProgress)
            {
                return;
            }

            var startedAt = StartWork(ticket, assignee, assignedAt, now);
            AddConversation(ticket, assignee, startedAt, now);
        }

        private DateTime Assign(Ticket ticket, User assignee, DateTime until)
        {
            ticket.Assignee = assignee;
            var assignedAt = Between(ticket.CreatedAt, Min(until, ticket.CreatedAt.AddHours(4)), 0.05, 0.6);
            AddEntry(ticket, team.Admin, TicketCommentKind.Assignment, TicketTimelineMessages.AssignedTo(assignee.FullName), assignedAt);
            return assignedAt;
        }

        private DateTime StartWork(Ticket ticket, User assignee, DateTime assignedAt, DateTime until)
        {
            var startedAt = Between(assignedAt, Min(until, assignedAt.AddHours(24)), 0.1, 0.5);
            ChangeStatus(ticket, assignee, TicketStatus.InProgress, startedAt);
            AddEntry(ticket, assignee, TicketCommentKind.Comment, DemoContent.FirstResponse, Between(startedAt, Min(until, startedAt.AddHours(2)), 0.1, 0.9));
            return startedAt;
        }

        private void AddConversation(Ticket ticket, User assignee, DateTime from, DateTime until)
        {
            var messageCount = faker.Random.Int(0, 2);
            var steps = faker.Random.Shuffle(Enumerable.Range(0, DemoContent.ConversationSteps.Length)).Take(messageCount).Order();
            var times = Enumerable.Range(0, messageCount).Select(_ => Between(from, until, 0.2, 0.9)).Order();
            foreach (var (step, at) in steps.Zip(times))
            {
                AddEntry(ticket, assignee, TicketCommentKind.Comment, DemoContent.ConversationSteps[step], at);
            }
        }

        private void ChangeStatus(Ticket ticket, User author, TicketStatus status, DateTime at)
        {
            var previousStatus = ticket.Status;
            ticket.ChangeStatus(status, at);
            AddEntry(ticket, author, TicketCommentKind.StatusChange, TicketTimelineMessages.StatusChanged(previousStatus, status), at);
        }

        private static void AddEntry(Ticket ticket, User author, TicketCommentKind kind, string body, DateTime at)
        {
            ticket.Comments.Add(new TicketComment { Author = author, Kind = kind, Body = body, CreatedAt = at });
            ticket.UpdatedAt = ticket.UpdatedAt > at ? ticket.UpdatedAt : at;
        }

        private User PickAssignee(DateTime createdAt)
        {
            if (createdAt < now.AddDays(-35) && faker.Random.Bool(0.2f))
            {
                return team.FormerAgent;
            }

            return faker.Random.Bool(0.1f) ? team.Admin : faker.PickRandom(team.Agents);
        }

        private DateTime Between(DateTime from, DateTime until, double minFraction, double maxFraction)
        {
            if (until <= from)
            {
                return Min(from, now);
            }

            var fraction = faker.Random.Double(minFraction, maxFraction);
            return Min(from + (until - from) * fraction, now);
        }

        private static DateTime Min(DateTime first, DateTime second) => first <= second ? first : second;
    }
}
