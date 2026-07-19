using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Bookings;

/// <summary>
/// The only persisted occupancy (decision 2). <see cref="StartUtc"/>/<see cref="EndUtc"/> are the
/// time range the §6.3 exclusion constraint guards — no two active bookings for a provider may
/// overlap. Times and price are snapshotted so editing availability or pricing never disturbs an
/// existing booking. Financial-retention: never hard-deleted.
/// </summary>
public class Booking
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid CustomerUserId { get; set; }

    public Guid ProviderId { get; set; }

    public Guid ServiceId { get; set; }

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.PendingApproval;

    /// <summary>Snapshot of the service's booking mode at reservation time.</summary>
    public BookingMode BookingMode { get; set; }

    public PaymentMode PaymentMode { get; set; } = PaymentMode.PerBooking;

    /// <summary>Snapshot of the service price at reservation time.</summary>
    public decimal PriceSnapshot { get; set; }

    public string Currency { get; set; } = "ZAR";

    /// <summary>Optional note from the customer to the provider — the §3 stand-in for chat.</summary>
    public string? CustomerNote { get; set; }

    public string? CancellationReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ConfirmedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime? CancelledAt { get; set; }
}
