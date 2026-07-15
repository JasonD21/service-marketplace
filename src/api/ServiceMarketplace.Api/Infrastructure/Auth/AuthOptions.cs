namespace ServiceMarketplace.Api.Infrastructure.Auth;

/// <summary>
/// Magic-link + demo-login behaviour (bound from the <c>Auth</c> section). All knobs are
/// config-driven so TTLs, throttles, and the demo backdoor can be tuned per environment.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>Magic-link token TTL — short (§7.3). Single-use regardless.</summary>
    public int MagicLinkTtlMinutes { get; set; } = 15;

    /// <summary>
    /// Public origin of the SvelteKit app/BFF. The emailed link is
    /// <c>{AppBaseUrl}/auth/verify?token=…</c> — pointed at the BFF route, which verifies against
    /// this API server-side (§7.4).
    /// </summary>
    public string AppBaseUrl { get; set; } = "http://localhost:5173";

    /// <summary>From-address for magic-link emails. <c>onboarding@resend.dev</c> works in test.</summary>
    public string EmailFrom { get; set; } = "onboarding@resend.dev";

    public string EmailFromName { get; set; } = "Service Marketplace";

    /// <summary>
    /// Enables <c>POST /api/auth/demo-login</c> — a deliberate backdoor issuing a session for a
    /// seeded persona (the three demo doors). Gated because it hands out sessions (incl. admin)
    /// with no email round-trip. On in the test-mode demo; off anywhere real.
    /// </summary>
    public bool DemoLoginEnabled { get; set; } = true;

    /// <summary>Per-email throttle (§7.3): min seconds between link requests for one address.</summary>
    public int RequestCooldownSeconds { get; set; } = 60;

    /// <summary>Per-email throttle: max link requests per rolling hour for one address.</summary>
    public int RequestsPerEmailPerHour { get; set; } = 5;
}
