using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace HelpdeskAdmin.Api.Infrastructure.Security;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(subject, out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated principal has no numeric subject claim.");
    }
}
