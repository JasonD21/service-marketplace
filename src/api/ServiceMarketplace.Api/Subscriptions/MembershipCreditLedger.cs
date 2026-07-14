namespace ServiceMarketplace.Api.Subscriptions;

/// <summary>
/// One append-only entry in a membership's credit ledger (decision 4). Balance = sum of
/// <see cref="Amount"/> (signed: +Grant, −Redemption, −Expiry). A redemption carries its
/// <see cref="BookingId"/> so a retried booking can't double-spend. No rollover in v1 — credits
/// expire at period end.
/// </summary>
public class MembershipCreditLedger
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid CustomerMembershipId { get; set; }

    public LedgerEntryType EntryType { get; set; }

    /// <summary>Signed credit delta: positive grant, negative redemption/expiry.</summary>
    public int Amount { get; set; }

    /// <summary>Set on a redemption — the booking the credit was spent on (idempotency key).</summary>
    public Guid? BookingId { get; set; }

    /// <summary>Identifies the billing period the entry belongs to (e.g. "2026-06").</summary>
    public required string PeriodKey { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
