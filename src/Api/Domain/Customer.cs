namespace HelpdeskAdmin.Api.Domain;

public sealed class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Company { get; set; }
    public required string Email { get; set; }
    public string? Phone { get; set; }
    public string? Country { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Ticket> Tickets { get; } = new List<Ticket>();
}
