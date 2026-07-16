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

    // --- Paystack payout (a transfer recipient; §5.3). Payout-ready = a recipient exists. ---
    /// <summary>Paystack transfer recipient code (<c>RCP_…</c>) — the payout target for releases.</summary>
    public string? PaystackRecipientCode { get; set; }

    /// <summary>Paystack bank code (SA/ZAR) the recipient was created against.</summary>
    public string? BankCode { get; set; }

    /// <summary>Bank display name, snapshotted for the dashboard.</summary>
    public string? BankName { get; set; }

    /// <summary>Last 4 digits of the payout account — display only; we don't persist the full number.</summary>
    public string? AccountNumberLast4 { get; set; }

    /// <summary>Account holder name (resolved from Paystack where available).</summary>
    public string? AccountName { get; set; }

    /// <summary>True once a Paystack recipient exists — the onboarding gate for listing/receiving.</summary>
    public bool IsPayoutReady => PaystackRecipientCode is not null;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
