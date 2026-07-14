namespace ServiceMarketplace.Api.Bookings;

/// <summary>
/// The Stripe money record for a per-booking charge, 1:1 with a <see cref="Booking"/> (membership-
/// credit bookings have none). Lifecycle is tracked here, separate from the booking (decision 3).
/// Amounts are Stripe minor units (cents) as <c>long</c>, matching Stripe.NET. The commission rate
/// is snapshotted so a later tier change doesn't rewrite history (decision 6).
/// </summary>
public class Payment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid BookingId { get; set; }

    public PaymentKind Kind { get; set; }

    // --- Stripe ids (populated as the charge progresses; see PaymentKind) ---
    public string? StripePaymentIntentId { get; set; }

    /// <summary>Set for a <see cref="PaymentKind.DeferredCharge"/> at booking, before the PI exists.</summary>
    public string? StripeSetupIntentId { get; set; }

    public string? StripeChargeId { get; set; }

    public PaymentStatus Status { get; set; }

    /// <summary>Total charge, in minor units.</summary>
    public long Amount { get; set; }

    public string Currency { get; set; } = "USD";

    /// <summary>The platform's application fee, in minor units.</summary>
    public long ApplicationFeeAmount { get; set; }

    /// <summary>Commission percentage applied at charge time (e.g. 15 = 15%).</summary>
    public decimal CommissionPctSnapshot { get; set; }

    /// <summary>Card-specific capture deadline read from the Charge — never assume a flat 7 days (§5.5).</summary>
    public DateTime? CaptureBefore { get; set; }

    public DateTime? CapturedAt { get; set; }

    public DateTime? RefundedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
