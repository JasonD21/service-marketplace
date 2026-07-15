using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Api.Infrastructure.Auth;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// Owns the <c>refresh_tokens</c> table: issuance, single-use rotation, revocation, and
/// replay detection (§7.4). Only token hashes are stored. Each method saves its own changes so
/// the refresh-token side is self-contained.
/// </summary>
public sealed class RefreshTokenService(AppDbContext db, IOptions<JwtOptions> options)
{
    private readonly JwtOptions _options = options.Value;

    /// <summary>Issue a new refresh token for a user; returns the raw token (persisted hashed).</summary>
    public async Task<(string RawToken, DateTime ExpiresAt)> IssueAsync(Guid userId, CancellationToken ct)
    {
        var (raw, entity) = Create(userId);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(ct);
        return (raw, entity.ExpiresAt);
    }

    /// <summary>
    /// Validate and rotate a presented refresh token. On success the old token is revoked and
    /// linked to its replacement. A revoked token being replayed means the chain is compromised,
    /// so every active token for that user is revoked.
    /// </summary>
    public async Task<(RefreshStatus Status, Guid UserId, string? RawToken, DateTime ExpiresAt)> RotateAsync(
        string rawToken, CancellationToken ct)
    {
        var hash = TokenHasher.Hash(rawToken);
        var existing = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing is null)
            return (RefreshStatus.Invalid, Guid.Empty, null, default);

        if (existing.RevokedAt is not null)
        {
            await RevokeAllForUserAsync(existing.UserId, ct);
            return (RefreshStatus.Reuse, existing.UserId, null, default);
        }

        if (existing.ExpiresAt <= DateTime.UtcNow)
            return (RefreshStatus.Invalid, Guid.Empty, null, default);

        var (raw, replacement) = Create(existing.UserId);
        db.RefreshTokens.Add(replacement);
        existing.RevokedAt = DateTime.UtcNow;
        existing.ReplacedByTokenId = replacement.Id;
        await db.SaveChangesAsync(ct);

        return (RefreshStatus.Ok, existing.UserId, raw, replacement.ExpiresAt);
    }

    /// <summary>Revoke a single presented token (logout). No-op if unknown/already revoked.</summary>
    public async Task RevokeAsync(string rawToken, CancellationToken ct)
    {
        var hash = TokenHasher.Hash(rawToken);
        await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow), ct);
    }

    private async Task RevokeAllForUserAsync(Guid userId, CancellationToken ct) =>
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow), ct);

    private (string RawToken, RefreshToken Entity) Create(Guid userId)
    {
        var raw = TokenHasher.NewRawToken();
        return (raw, new RefreshToken
        {
            UserId = userId,
            TokenHash = TokenHasher.Hash(raw),
            ExpiresAt = DateTime.UtcNow.AddDays(_options.RefreshTokenDays)
        });
    }
}
