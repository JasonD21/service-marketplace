namespace ServiceMarketplace.Api.Identity;

// ── Requests ──────────────────────────────────────────────────────────────────
public sealed record MagicLinkRequest(string Email);
public sealed record MagicLinkVerifyRequest(string Token);
public sealed record RefreshRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);
public sealed record DemoLoginRequest(string Persona);

// ── Responses ─────────────────────────────────────────────────────────────────
/// <summary>
/// The token pair handed to the BFF, which seals it into the session cookie. Deliberately lean —
/// the BFF derives identity/roles by decoding the (self-issued, trusted) access token, and
/// <c>GET /me</c> is the authoritative identity read.
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    bool IsNewUser = false
);

/// <summary>Identity view for <c>GET /api/auth/me</c>, derived from the caller's token claims.</summary>
public sealed record UserSummary(
    Guid Id,
    string Email,
    string? DisplayName,
    string[] Roles,
    Guid? ProviderId
);
