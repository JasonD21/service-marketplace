namespace ServiceMarketplace.Api.Providers;

// ── Requests ──────────────────────────────────────────────────────────────────
/// <summary>Become-a-provider + payout setup in one step: public name + SA bank details.</summary>
public sealed record PayoutAccountRequest(
    string DisplayName,
    string BankCode,
    string? BankName,
    string AccountNumber
);

public sealed record UpdateProfileRequest(
    string DisplayName,
    string? Bio,
    string? Category,
    string? Location,
    BookingMode DefaultBookingMode
);

// ── Responses ─────────────────────────────────────────────────────────────────
public sealed record BankDto(string Name, string Code);

/// <summary>Non-sensitive view of a provider's payout account (last-4 only, never the full number).</summary>
public sealed record PayoutAccountDto(
    string? BankName,
    string? AccountNumberLast4,
    string? AccountName
);

public sealed record ProviderProfileDto(
    Guid Id,
    string DisplayName,
    string? Bio,
    string? Category,
    string? Location,
    BookingMode DefaultBookingMode,
    string Status,
    double AvgRating,
    int ReviewCount,
    bool PayoutReady,
    PayoutAccountDto? PayoutAccount
);

/// <summary>The onboarding rollup the dashboard reads to decide what to prompt for.</summary>
public sealed record ProviderStatusDto(
    string Status,
    bool PayoutReady,
    bool ProfileComplete
);
