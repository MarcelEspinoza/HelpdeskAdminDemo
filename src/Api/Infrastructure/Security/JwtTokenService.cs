using System.Security.Claims;
using HelpdeskAdmin.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace HelpdeskAdmin.Api.Infrastructure.Security;

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public sealed class JwtTokenService(
    IOptions<JwtOptions> options,
    JwtSigningKeyProvider signingKeyProvider,
    TimeProvider clock)
{
    private readonly JsonWebTokenHandler tokenHandler = new();

    public AccessToken CreateToken(User user)
    {
        var jwt = options.Value;
        var issuedAt = clock.GetUtcNow().UtcDateTime;
        var expiresAt = issuedAt.AddMinutes(jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.FullName),
                new Claim(HelpdeskClaimTypes.Role, user.Role.ToString())
            ]),
            SigningCredentials = new SigningCredentials(signingKeyProvider.SigningKey, SecurityAlgorithms.HmacSha256)
        };

        return new AccessToken(tokenHandler.CreateToken(descriptor), expiresAt);
    }
}
