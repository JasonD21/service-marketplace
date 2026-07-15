namespace ServiceMarketplace.Api.Infrastructure.Auth;

/// <summary>
/// JWT signing/validation config (bound from the <c>Jwt</c> section). The signing key is a
/// secret — it lives in user-secrets locally and a Render env var in prod, never in appsettings.
/// Symmetric HMAC-SHA256: one API issues and validates its own tokens, so an asymmetric key pair
/// would be ceremony for no gain.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>≥32-byte secret for HMAC-SHA256. Empty in appsettings; supplied out-of-band.</summary>
    public string SigningKey { get; set; } = "";

    public string Issuer { get; set; } = "service-marketplace";

    public string Audience { get; set; } = "service-marketplace";

    /// <summary>Access-token lifetime. Short — the refresh token covers longevity.</summary>
    public int AccessTokenMinutes { get; set; } = 15;

    /// <summary>Refresh-token lifetime. Rotated on every use (§7.4).</summary>
    public int RefreshTokenDays { get; set; } = 30;
}
