using System.ComponentModel.DataAnnotations;
using HelpdeskAdmin.Api.Domain;

namespace HelpdeskAdmin.Api.Features.Auth;

public sealed record LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string Password { get; init; } = string.Empty;
}

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, CurrentUserResponse User);

public sealed record CurrentUserResponse(int Id, string FullName, string Email, UserRole Role)
{
    public static CurrentUserResponse From(User user) => new(user.Id, user.FullName, user.Email, user.Role);
}
