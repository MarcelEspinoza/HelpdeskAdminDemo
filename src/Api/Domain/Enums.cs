namespace HelpdeskAdmin.Api.Domain;

public enum UserRole
{
    Admin = 1,
    Agent = 2
}

public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}

public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Urgent = 4
}

public enum TicketCommentKind
{
    Comment = 1,
    StatusChange = 2,
    Assignment = 3
}
