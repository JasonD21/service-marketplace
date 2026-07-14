namespace ServiceMarketplace.Api.Catalog;

/// <summary>
/// A provider's recurring membership plan: customers subscribe and receive
/// <see cref="CreditsPerPeriod"/> redeemable credits per period. The Stripe Product/Price live
/// on the provider's connected account (§5.5c), hence the nullable Stripe ids.
/// </summary>
public class MembershipPlan
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ProviderId { get; set; }

    public required string Name { get; set; }

    public decimal Price { get; set; }

    public string Currency { get; set; } = "USD";

    public MembershipInterval Interval { get; set; } = MembershipInterval.Monthly;

    public int CreditsPerPeriod { get; set; }

    // --- Applicability: a queryable scope kind plus the variable detail ---

    public MembershipScope AppliesToScope { get; set; } = MembershipScope.AllServices;

    /// <summary>Used when <see cref="AppliesToScope"/> is SpecificServices; mapped to jsonb.</summary>
    public List<Guid> AppliesToServiceIds { get; set; } = [];

    /// <summary>Used when <see cref="AppliesToScope"/> is Category.</summary>
    public string? AppliesToCategory { get; set; }

    public bool IsActive { get; set; } = true;

    // --- Stripe (created on the connected account, Chunk 11) ---
    public string? StripeProductId { get; set; }

    public string? StripePriceId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
