using Microsoft.AspNetCore.Identity;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// The single user record. Everyone signs up a Customer; becoming a provider attaches a
/// <c>ProviderProfile</c>, and admin is the <see cref="IsPlatformAdmin"/> flag — roles are
/// derived from domain state (decision 1), not an AspNetRoles table.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        // App-side v7 (time-ordered) Guid: non-enumerable and index-local. Npgsql has no
        // server-side sequential-guid generator, so we set it here. EF overwrites this during
        // materialization, so a user loaded from the DB keeps its stored id.
        Id = Guid.CreateVersion7();
    }

    /// <summary>Optional friendly name; not collected at magic-link signup (email only).</summary>
    public string? DisplayName { get; set; }

    public bool IsPlatformAdmin { get; set; }
}
