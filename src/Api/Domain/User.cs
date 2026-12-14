namespace HelpdeskAdmin.Api.Domain;

public sealed class User
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public ICollection<Ticket> AssignedTickets { get; } = new List<Ticket>();

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
