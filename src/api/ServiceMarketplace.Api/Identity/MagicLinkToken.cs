namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// A single-use, hashed magic-link token. Only the hash is persisted (§7.3) — the raw token
/// exists only in the emailed link. Rows are pruned once expired or consumed.
/// </summary>
public class MagicLinkToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>The email the link was sent to; a user may not exist yet at signup.</summary>
    public required string Email { get; set; }

    /// <summary>Set once the email resolves to a user; null for a first-time signup.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Hash of the raw token — never the token itself.</summary>
    public required string TokenHash { get; set; }

    public MagicLinkPurpose Purpose { get; set; }

    public DateTime ExpiresAt { get; set; }

    /// <summary>Set when redeemed; enforces single-use.</summary>
    public DateTime? ConsumedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
