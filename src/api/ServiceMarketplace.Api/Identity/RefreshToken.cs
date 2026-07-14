namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// A hashed, rotating refresh token. The BFF holds the raw token; only its hash is persisted.
/// Rotation links a superseded token to its replacement so reuse of an old token is detectable
/// (§7.4).
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid UserId { get; set; }

    /// <summary>Hash of the raw refresh token.</summary>
    public required string TokenHash { get; set; }

    public DateTime ExpiresAt { get; set; }

    /// <summary>Set when revoked (logout or rotation).</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>The token that superseded this one on rotation — forms the rotation chain.</summary>
    public Guid? ReplacedByTokenId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
