using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// Builds the JWT claim set for a user from <em>domain state</em> (decision 1 / §7.5): every user
/// is a <c>customer</c>; a <c>provider</c> claim (plus <c>provider_id</c>) is added iff a
/// <c>ProviderProfile</c> exists; <c>admin</c> iff <see cref="ApplicationUser.IsPlatformAdmin"/>.
/// The onboarding gate (charges_enabled) is a separate per-endpoint check, not a role.
/// </summary>
public sealed class AuthClaimsFactory(AppDbContext db)
{
    public async Task<List<Claim>> BuildAsync(ApplicationUser user, CancellationToken ct)
    {
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email ?? ""),
            new("role", "customer")
        };

        // ProviderProfile is 1:1 with the user and its id is stable, so caching it in the token is
        // safe. A customer who becomes a provider mid-session picks up the claim on next refresh.
        var providerId = await db.ProviderProfiles
            .Where(p => p.UserId == user.Id)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(ct);

        if (providerId is not null)
        {
            claims.Add(new Claim("role", "provider"));
            claims.Add(new Claim("provider_id", providerId.Value.ToString()));
        }

        if (user.IsPlatformAdmin)
            claims.Add(new Claim("role", "admin"));

        return claims;
    }
}
