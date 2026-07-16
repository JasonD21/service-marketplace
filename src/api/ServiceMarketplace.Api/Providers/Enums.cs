namespace ServiceMarketplace.Api.Providers;

/// <summary>Lifecycle of a provider's account. Persisted as a string.</summary>
public enum ProviderStatus
{
    /// <summary>Profile created but not yet payout-ready (no Paystack transfer recipient).</summary>
    Onboarding,

    /// <summary>Payout-ready — can list services and receive bookings.</summary>
    Active,

    /// <summary>Soft-deleted / moderated off the marketplace.</summary>
    Suspended
}

/// <summary>
/// How a booking is initiated. Lives on the sell-side root because Catalog and Bookings both
/// belong to a provider and depend on Providers — keeping the shared enum here avoids a
/// back-edge from Providers into Catalog. Persisted as a string.
/// </summary>
public enum BookingMode
{
    /// <summary>Books straight to Confirmed.</summary>
    Instant,

    /// <summary>Books to PendingApproval; the provider approves or declines.</summary>
    Request
}
