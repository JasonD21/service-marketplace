namespace ServiceMarketplace.Api.Subscriptions;

/// <summary>Provider→platform commission tier. Free is the default and carries no Stripe sub.</summary>
public enum ProviderTier
{
    Free,
    Pro
}

/// <summary>State of a provider's commission subscription.</summary>
public enum ProviderSubscriptionStatus
{
    Active,
    PastDue,
    Canceled
}

/// <summary>State of a customer's membership on a provider's connected account.</summary>
public enum MembershipStatus
{
    Active,
    PastDue,
    Suspended,
    Canceled
}

/// <summary>An entry in the append-only credit ledger (decision 4).</summary>
public enum LedgerEntryType
{
    Grant,
    Redemption,
    Expiry
}
