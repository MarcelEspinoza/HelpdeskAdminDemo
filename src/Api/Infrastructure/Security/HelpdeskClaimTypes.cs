using Microsoft.IdentityModel.JsonWebTokens;

namespace HelpdeskAdmin.Api.Infrastructure.Security;

public static class HelpdeskClaimTypes
{
    public const string Role = "role";
    public const string Name = JwtRegisteredClaimNames.Name;
}
