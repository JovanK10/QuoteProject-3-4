using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Auth;

public sealed class JwtTokenService(JwtOptions options)
{
    public const string RoleClaim = "role";

    private readonly JsonWebTokenHandler _handler = new();

    public (string Token, DateTimeOffset ExpiresAt) CreateToken(AppUser user, DateTimeOffset now)
    {
        var expiresAt = now.AddMinutes(options.AccessTokenMinutes);

        // Email namerno nije u tokenu: JWT sadrzaj moze da procita svako ko ima token.
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            Expires = expiresAt.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [RoleClaim] = user.Role.ToString()
            },
            SigningCredentials = new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha256)
        });

        return (token, expiresAt);
    }
}
