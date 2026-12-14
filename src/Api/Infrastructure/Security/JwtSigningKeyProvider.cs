using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HelpdeskAdmin.Api.Infrastructure.Security;

public sealed class JwtSigningKeyProvider
{
    public JwtSigningKeyProvider(IOptions<JwtOptions> options, IHostEnvironment environment, ILogger<JwtSigningKeyProvider> logger)
    {
        var configuredKey = options.Value.Key;
        var key = string.IsNullOrWhiteSpace(configuredKey)
            ? CreateEphemeralKey(environment, logger)
            : configuredKey;

        var keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < JwtOptions.MinimumKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:Key must be at least {JwtOptions.MinimumKeyBytes} bytes long.");
        }

        SigningKey = new SymmetricSecurityKey(keyBytes);
    }

    public SymmetricSecurityKey SigningKey { get; }

    private static string CreateEphemeralKey(IHostEnvironment environment, ILogger logger)
    {
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Jwt:Key is not configured. Provide it through configuration, for example the Jwt__Key environment variable.");
        }

        logger.LogWarning("Jwt:Key is not configured; using a random development key. Issued tokens become invalid when the API restarts.");
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}
