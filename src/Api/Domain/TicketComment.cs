namespace HelpdeskAdmin.Api.Domain;

public sealed class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public int AuthorId { get; set; }
    public User Author { get; set; } = null!;
    public TicketCommentKind Kind { get; set; } = TicketCommentKind.Comment;
    public required string Body { get; set; }
    public DateTime CreatedAt { get; set; }
}
