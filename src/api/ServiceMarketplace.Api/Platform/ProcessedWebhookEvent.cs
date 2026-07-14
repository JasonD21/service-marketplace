namespace ServiceMarketplace.Api.Platform;

/// <summary>
/// The webhook idempotency guard (§5.10): the Stripe event id is the primary key, so a replayed
/// event is rejected by the unique key. A durable, auditable financial record — Postgres, not Redis.
/// </summary>
public class ProcessedWebhookEvent
{
    /// <summary>The Stripe event id — primary key.</summary>
    public required string StripeEventId { get; set; }

    public required string Type { get; set; }

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
