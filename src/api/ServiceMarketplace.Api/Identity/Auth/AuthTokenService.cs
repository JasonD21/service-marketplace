using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// Orchestrates the two token halves into an <see cref="AuthTokens"/> pair. The single seam used
/// by magic-link verify, refresh, and demo-login — so claim-building and token issuance stay in
/// one place.
/// </summary>
public sealed class AuthTokenService(AppDbContext db, JwtIssuer jwt, RefreshTokenService refresh, AuthClaimsFactory claims)
{
    /// <summary>Mint a fresh access + refresh pair for a user (login / demo-login / verify).</summary>
    public async Task<AuthTokens> IssueForUserAsync(ApplicationUser user, CancellationToken ct)
    {
        var claimList = await claims.BuildAsync(user, ct);
        var (access, accessExp) = jwt.CreateAccessToken(claimList);
        var (rawRefresh, refreshExp) = await refresh.IssueAsync(user.Id, ct);
        return new AuthTokens(access, accessExp, rawRefresh, refreshExp);
    }

    /// <summary>
    /// Rotate a refresh token and mint a new access token from the user's <em>current</em> claims,
    /// so a role that changed since the last login (e.g. became a provider) is reflected.
    /// </summary>
    public async Task<RefreshResult> RefreshAsync(string rawRefresh, CancellationToken ct)
    {
        var (status, userId, newRaw, refreshExp) = await refresh.RotateAsync(rawRefresh, ct);
        if (status is RefreshStatus.Invalid) return RefreshResult.Invalid;
        if (status is RefreshStatus.Reuse) return RefreshResult.Reuse;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return RefreshResult.Invalid;   // user vanished — treat as invalid

        var claimList = await claims.BuildAsync(user, ct);
        var (access, accessExp) = jwt.CreateAccessToken(claimList);

        return RefreshResult.Ok(new AuthTokens(access, accessExp, newRaw!, refreshExp));
    }
}
