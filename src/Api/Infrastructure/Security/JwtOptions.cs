using System.ComponentModel.DataAnnotations;

namespace HelpdeskAdmin.Api.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumKeyBytes = 32;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    public string? Key { get; init; }

    [Range(5, 1440)]
    public int ExpiryMinutes { get; init; } = 120;
}
