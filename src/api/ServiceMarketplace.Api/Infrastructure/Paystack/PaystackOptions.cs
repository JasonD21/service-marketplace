namespace ServiceMarketplace.Api.Infrastructure.Paystack;

/// <summary>
/// Paystack config (bound from the <c>Paystack</c> section). The secret key is a secret — it lives
/// in user-secrets locally and a Render env var in prod. South-Africa platform, so <c>ZAR</c>.
/// </summary>
public sealed class PaystackOptions
{
    public const string SectionName = "Paystack";

    /// <summary>Server-side secret key (<c>sk_test_…</c>). Empty in appsettings; supplied out-of-band.</summary>
    public string SecretKey { get; set; } = "";

    /// <summary>Public key (<c>pk_test_…</c>) — used by the browser checkout in later chunks.</summary>
    public string PublicKey { get; set; } = "";

    public string BaseUrl { get; set; } = "https://api.paystack.co";

    /// <summary>Marketplace currency. Amounts are minor units (ZAR cents) end-to-end.</summary>
    public string Currency { get; set; } = "ZAR";
}
