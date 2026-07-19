using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Platform;

/// <summary>
/// The single admin-editable settings row (logical singleton, enforced by seeding). Commission
/// percentages are whole percents (15 = 15%). The booking knobs are the §6.7 bounding values.
/// Defaults below are placeholders the admin can tune.
/// </summary>
public class PlatformSettings : IUpdatable
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public decimal FreeCommissionPct { get; set; } = 15m;

    public decimal ProCommissionPct { get; set; } = 10m;

    public decimal ProPlanMonthlyPrice { get; set; } = 299m;

    public string Currency { get; set; } = "ZAR";

    public int CancellationWindowHours { get; set; } = 24;

    /// <summary>How long a request-mode booking may sit unapproved before it expires (§6.4);
    /// also capped by the slot's start time.</summary>
    public int RequestApprovalWindowHours { get; set; } = 24;

    public int MinLeadTimeMinutes { get; set; } = 120;

    public int MaxHorizonDays { get; set; } = 60;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
