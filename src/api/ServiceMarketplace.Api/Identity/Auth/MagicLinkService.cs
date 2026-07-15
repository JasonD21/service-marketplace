using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Api.Infrastructure.Auth;
using ServiceMarketplace.Api.Infrastructure.Email;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// The magic-link round trip (§7.2–7.3). Request is enumeration-safe (the caller always gets the
/// same answer) and per-email throttled; verify consumes the single-use token atomically, creates
/// the user on first sight, and issues the JWT pair.
/// </summary>
public sealed class MagicLinkService(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    IEmailSender email,
    AuthTokenService tokens,
    IMemoryCache cache,
    IOptions<AuthOptions> options,
    ILogger<MagicLinkService> logger)
{
    private readonly AuthOptions _options = options.Value;

    /// <summary>
    /// Issue and email a magic link. Never reveals whether the email is known, and silently drops
    /// once the per-email throttle trips — the endpoint returns the same response regardless.
    /// </summary>
    public async Task RequestAsync(string rawEmail, CancellationToken ct)
    {
        var normalizedEmail = rawEmail.Trim().ToLowerInvariant();
        if (!TryAcquire(normalizedEmail))
        {
            logger.LogInformation("Magic-link request throttled for {Email}", normalizedEmail);
            return;
        }

        var user = await users.FindByEmailAsync(normalizedEmail);
        var purpose = user is null ? MagicLinkPurpose.Signup : MagicLinkPurpose.Login;

        var raw = TokenHasher.NewRawToken();
        db.MagicLinkTokens.Add(new MagicLinkToken
        {
            Email = normalizedEmail,
            UserId = user?.Id,
            TokenHash = TokenHasher.Hash(raw),
            Purpose = purpose,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_options.MagicLinkTtlMinutes)
        });
        await db.SaveChangesAsync(ct);

        var link = $"{_options.AppBaseUrl}/auth/verify?token={raw}";
        await email.SendMagicLinkAsync(normalizedEmail, link, purpose, ct);
    }

    /// <summary>
    /// Consume a magic-link token and issue tokens. Returns <see cref="MagicLinkVerifyResult.Fail"/>
    /// for anything unknown / expired / already-consumed (a single generic failure — no detail
    /// leaked). The consume is an atomic conditional update so a token can't be redeemed twice.
    /// </summary>
    public async Task<MagicLinkVerifyResult> VerifyAsync(string rawToken, CancellationToken ct)
    {
        var hash = TokenHasher.Hash(rawToken);
        var token = await db.MagicLinkTokens.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (token is null || token.ConsumedAt is not null || token.ExpiresAt <= DateTime.UtcNow)
            return MagicLinkVerifyResult.Fail;

        // Single-use, race-safe: only the transaction that flips ConsumedAt from null wins.
        var consumed = await db.MagicLinkTokens
            .Where(t => t.Id == token.Id && t.ConsumedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ConsumedAt, DateTime.UtcNow), ct);
        if (consumed == 0)
            return MagicLinkVerifyResult.Fail;

        var user = token.UserId is { } userId
            ? await users.FindByIdAsync(userId.ToString())
            : await users.FindByEmailAsync(token.Email);

        var isNewUser = false;
        if (user is null)
        {
            user = new ApplicationUser { UserName = token.Email, Email = token.Email };
            var result = await users.CreateAsync(user);
            if (!result.Succeeded)
            {
                logger.LogError("Failed to create user for {Email}: {Errors}",
                    token.Email, string.Join("; ", result.Errors.Select(e => e.Description)));
                return MagicLinkVerifyResult.Fail;
            }
            isNewUser = true;
        }

        var pair = await tokens.IssueForUserAsync(user, ct);
        return new MagicLinkVerifyResult(true, pair, isNewUser);
    }

    // ── Per-email throttle (in-memory; single instance — §8.1) ────────────────────────────────
    // A cooldown entry enforces min spacing; a fixed-window counter caps requests per hour. The
    // counter object is mutated in place so its original absolute expiry (the window) is preserved.
    private sealed class Window { public int Count; }

    private bool TryAcquire(string email)
    {
        var cooldownKey = $"ml:cd:{email}";
        if (cache.TryGetValue(cooldownKey, out _))
            return false;

        var window = cache.GetOrCreate($"ml:ct:{email}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return new Window();
        })!;
        if (window.Count >= _options.RequestsPerEmailPerHour)
            return false;

        window.Count++;
        cache.Set(cooldownKey, true, TimeSpan.FromSeconds(_options.RequestCooldownSeconds));
        return true;
    }
}
