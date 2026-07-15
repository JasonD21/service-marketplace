namespace ServiceMarketplace.Api.Identity;

/// <summary>An issued access + refresh pair with their expiries. The raw refresh token is only
/// ever handed to the BFF, which seals it into the session cookie.</summary>
public sealed record AuthTokens(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt
);

/// <summary>Outcome of a refresh-token rotation.</summary>
public enum RefreshStatus
{
    /// <summary>Rotated successfully; a fresh pair was issued.</summary>
    Ok,

    /// <summary>Unknown or expired token — reject (401).</summary>
    Invalid,

    /// <summary>A revoked token was replayed — treated as compromise; the whole family is
    /// revoked (§7.4). Reject (401).</summary>
    Reuse
}

public sealed record RefreshResult(RefreshStatus Status, AuthTokens? Tokens)
{
    public static readonly RefreshResult Invalid = new(RefreshStatus.Invalid, null);
    public static readonly RefreshResult Reuse = new(RefreshStatus.Reuse, null);
    public static RefreshResult Ok(AuthTokens tokens) => new(RefreshStatus.Ok, tokens);
}

/// <summary>Outcome of consuming a magic-link token.</summary>
public sealed record MagicLinkVerifyResult(bool Success, AuthTokens? Tokens, bool IsNewUser)
{
    public static readonly MagicLinkVerifyResult Fail = new(false, null, false);
}
