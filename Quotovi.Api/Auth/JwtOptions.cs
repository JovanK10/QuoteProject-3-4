using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Quotovi.Api.Auth;

// Klasa, a ne record: record bi u ToString() ispisao i tajni kljuc.
public sealed class JwtOptions
{
    private const int MinSigningKeyBytes = 32;

    private JwtOptions(string issuer, string audience, string signingKey, int accessTokenMinutes)
    {
        Issuer = issuer;
        Audience = audience;
        SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        AccessTokenMinutes = accessTokenMinutes;
    }

    public string Issuer { get; }
    public string Audience { get; }
    public SymmetricSecurityKey SigningKey { get; }
    public int AccessTokenMinutes { get; }

    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection("Jwt");

        var signingKey = section["SigningKey"];
        if (signingKey is null || Encoding.UTF8.GetByteCount(signingKey) < MinSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey is missing or shorter than {MinSigningKeyBytes} bytes. See README.md for how to set it.");
        }

        var issuer = section["Issuer"];
        var audience = section["Audience"];
        var minutes = section.GetValue<int>("AccessTokenMinutes");
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || minutes <= 0)
        {
            throw new InvalidOperationException(
                "Jwt:Issuer and Jwt:Audience are required, and Jwt:AccessTokenMinutes must be positive.");
        }

        return new JwtOptions(issuer, audience, signingKey, minutes);
    }
}
