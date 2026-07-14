namespace ServiceMarketplace.Api.Subscriptions;

/// <summary>
/// A customer's membership to a provider's plan. The Stripe subscription and the customer's Stripe
/// Customer record both live on the provider's connected account (§5.5c) — the "same human, two
/// Stripe customer records" wrinkle. At most one Active membership per (customer, provider),
/// enforced by a filtered unique index.
/// </summary>
public class CustomerMembership
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid CustomerUserId { get; set; }

    public Guid ProviderId { get; set; }

    public Guid MembershipPlanId { get; set; }

    public MembershipStatus Status { get; set; } = MembershipStatus.Active;

    public DateTime? CurrentPeriodStart { get; set; }

    public DateTime? CurrentPeriodEnd { get; set; }

    /// <summary>The subscription on the provider's connected account.</summary>
    public string? StripeSubscriptionId { get; set; }

    /// <summary>The customer's Stripe Customer record on that provider's connected account.</summary>
    public string? ConnectedCustomerId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
