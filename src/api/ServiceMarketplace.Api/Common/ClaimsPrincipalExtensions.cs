using System.Security.Claims;

namespace ServiceMarketplace.Api.Common;

/// <summary>
/// Reads the identity our JWTs carry (verbatim `sub` / `provider_id` claims — `MapInboundClaims`
/// is off). The user/provider id is always taken from the token here, never from the client (§9).
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("sub"), out var id) ? id : null;

    public static Guid? GetProviderId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("provider_id"), out var id) ? id : null;
}
