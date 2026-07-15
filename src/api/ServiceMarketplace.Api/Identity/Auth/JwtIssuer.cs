using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ServiceMarketplace.Api.Infrastructure.Auth;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// Mints signed HS256 access tokens. Stateless and thread-safe — depends only on config, so it is
/// registered as a singleton. Uses a <see cref="ClaimsIdentity"/> (not the descriptor's claims
/// dictionary) so multiple <c>role</c> claims survive serialization.
/// </summary>
public sealed class JwtIssuer
{
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtOptions _options;
    private readonly SigningCredentials _credentials;

    public JwtIssuer(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        _credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }

    public (string Token, DateTime ExpiresAt) CreateAccessToken(IEnumerable<Claim> claims)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var token = Handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = _credentials
        });

        return (token, expires);
    }
}
