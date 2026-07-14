namespace ServiceMarketplace.Api.Bookings;

/// <summary>The booking lifecycle (§6.4). Persisted as a string; the active states drive the
/// <c>no_overlapping_active_bookings</c> exclusion constraint.</summary>
public enum BookingStatus
{
    PendingApproval,
    Confirmed,
    Completed,
    Declined,
    Expired,
    Cancelled
}

/// <summary>How a booking is paid for.</summary>
public enum PaymentMode
{
    /// <summary>A Stripe charge (hold or deferred charge).</summary>
    PerBooking,

    /// <summary>A redeemed membership credit — no Stripe path.</summary>
    MembershipCredit
}

/// <summary>Which Stripe primitive backs a <see cref="Payment"/> (§5.5).</summary>
public enum PaymentKind
{
    /// <summary>Manual-capture PaymentIntent held against the card.</summary>
    Hold,

    /// <summary>SetupIntent now, PaymentIntent off-session at delivery (far-out bookings).</summary>
    DeferredCharge
}

/// <summary>Payment lifecycle, decoupled from <see cref="BookingStatus"/> (decision 3).</summary>
public enum PaymentStatus
{
    RequiresCapture,
    Captured,
    Canceled,
    Refunded,
    PartiallyRefunded,
    Failed
}
