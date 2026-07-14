using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Providers;

/// <summary>
/// The sell-side profile attached when a user becomes a provider. Soft-deletes via
/// <see cref="Status"/> = <see cref="ProviderStatus.Suspended"/> (financial-retention rule) so
/// historical bookings keep a live reference. <see cref="AvgRating"/> / <see cref="ReviewCount"/>
/// are denormalized from Reviews.
/// </summary>
public class ProviderProfile : IUpdatable
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>1:1 with the user (unique). Derived server-side from the token, never the client.</summary>
    public Guid UserId { get; set; }

    public required string DisplayName { get; set; }

    public string? Bio { get; set; }

    /// <summary>R2 object key for the profile photo — we store the key, not a URL (§8.2).</summary>
    public string? PhotoKey { get; set; }

    public string? Category { get; set; }

    public string? Location { get; set; }

    public BookingMode DefaultBookingMode { get; set; } = BookingMode.Instant;

    public ProviderStatus Status { get; set; } = ProviderStatus.Onboarding;

    // --- Denormalized review aggregate (maintained from Reviews, Chunk 9) ---
    public double AvgRating { get; set; }

    public int ReviewCount { get; set; }

    // --- Stripe Connect (cached from account.updated; Stripe is the source of truth) ---
    public string? StripeConnectedAccountId { get; set; }

    public bool ChargesEnabled { get; set; }

    public bool PayoutsEnabled { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
