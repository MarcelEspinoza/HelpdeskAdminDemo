using System.ComponentModel.DataAnnotations;
using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Features.Users;

public sealed record UserListItem(
    int Id,
    string FullName,
    string Email,
    UserRole Role,
    bool IsActive,
    DateTime CreatedAt,
    int OpenTickets);

public sealed record AgentSummary(int Id, string FullName, UserRole Role);

public sealed record CreateUserRequest
{
    [Required, StringLength(100, MinimumLength = 3)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "The password must contain at least one letter and one digit.")]
    public string Password { get; init; } = string.Empty;

    [Required]
    public UserRole? Role { get; init; }
}

public sealed record ChangeUserStatusRequest
{
    [Required]
    public bool? IsActive { get; init; }
}

public sealed record ChangeUserRoleRequest
{
    [Required]
    public UserRole? Role { get; init; }
}
