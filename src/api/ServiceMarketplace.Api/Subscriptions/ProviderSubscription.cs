using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Subscriptions;

/// <summary>
/// A provider's commission tier, 1:1 with the provider. Free is the default and carries no Stripe
/// subscription; Pro carries one and bills the connected account (§5.5b). The effective commission
/// rate is derived from <see cref="Tier"/> + <c>PlatformSettings</c> (decision 6).
/// </summary>
public class ProviderSubscription : IUpdatable
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ProviderId { get; set; }

    public ProviderTier Tier { get; set; } = ProviderTier.Free;

    public ProviderSubscriptionStatus Status { get; set; } = ProviderSubscriptionStatus.Active;

    public DateTime? CurrentPeriodEnd { get; set; }

    /// <summary>The provider as a customer on the platform account.</summary>
    public string? StripeCustomerId { get; set; }

    /// <summary>Present only on the Pro tier.</summary>
    public string? StripeSubscriptionId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
