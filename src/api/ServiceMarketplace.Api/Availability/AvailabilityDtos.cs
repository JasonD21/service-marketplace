namespace ServiceMarketplace.Api.Availability;

// ── Recurring weekly rules ──────────────────────────────────────────────────────
public sealed record CreateRuleRequest(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TimeZone);

public sealed record UpdateRuleRequest(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TimeZone,
    bool IsActive);

public sealed record RuleDto(
    Guid Id,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TimeZone,
    bool IsActive);

// ── Date-specific exceptions ────────────────────────────────────────────────────
public sealed record CreateExceptionRequest(
    DateOnly Date,
    AvailabilityExceptionType Type,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Reason);

public sealed record ExceptionDto(
    Guid Id,
    DateOnly Date,
    AvailabilityExceptionType Type,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Reason);

// ── Generated slots (public availability) ───────────────────────────────────────
/// <summary>A bookable slot as UTC instants. Clients render them in the visitor's own timezone.</summary>
public sealed record SlotDto(DateTime StartUtc, DateTime EndUtc);
