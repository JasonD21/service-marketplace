using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Availability;

/// <summary>
/// Provider-owned availability: recurring weekly <see cref="AvailabilityRule"/>s and date-specific
/// <see cref="AvailabilityException"/>s (§6.1). Both are resolved by <c>userId</c> and owner-scoped;
/// both hard-delete freely, since bookings snapshot their own times (§4). A <c>null</c> list return
/// means "not a provider" (distinct from an empty list).
/// </summary>
public sealed class AvailabilityService(AppDbContext db)
{
    // ── Rules ───────────────────────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<AvailabilityRule>?> ListRulesAsync(Guid userId, CancellationToken ct)
    {
        if (await ProviderIdOf(userId, ct) is not { } providerId) return null;
        return await db.AvailabilityRules.AsNoTracking()
            .Where(r => r.ProviderId == providerId)
            .OrderBy(r => r.DayOfWeek).ThenBy(r => r.StartTime)
            .ToListAsync(ct);
    }

    public async Task<AvailabilityRule?> CreateRuleAsync(Guid userId, CreateRuleRequest request, CancellationToken ct)
    {
        if (await ProviderIdOf(userId, ct) is not { } providerId) return null;
        var rule = new AvailabilityRule
        {
            ProviderId = providerId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            TimeZone = request.TimeZone,
            IsActive = true
        };
        db.AvailabilityRules.Add(rule);
        await db.SaveChangesAsync(ct);
        return rule;
    }

    public async Task<AvailabilityRule?> UpdateRuleAsync(Guid userId, Guid id, UpdateRuleRequest request, CancellationToken ct)
    {
        var rule = await FindOwnedRuleAsync(userId, id, ct);
        if (rule is null) return null;
        rule.DayOfWeek = request.DayOfWeek;
        rule.StartTime = request.StartTime;
        rule.EndTime = request.EndTime;
        rule.TimeZone = request.TimeZone;
        rule.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return rule;
    }

    public async Task<bool> DeleteRuleAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var rule = await FindOwnedRuleAsync(userId, id, ct);
        if (rule is null) return false;
        db.AvailabilityRules.Remove(rule);
        await db.SaveChangesAsync(ct);
        return true;
    }

    // ── Exceptions ──────────────────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<AvailabilityException>?> ListExceptionsAsync(Guid userId, CancellationToken ct)
    {
        if (await ProviderIdOf(userId, ct) is not { } providerId) return null;
        return await db.AvailabilityExceptions.AsNoTracking()
            .Where(e => e.ProviderId == providerId)
            .OrderBy(e => e.Date)
            .ToListAsync(ct);
    }

    public async Task<AvailabilityException?> CreateExceptionAsync(Guid userId, CreateExceptionRequest request, CancellationToken ct)
    {
        if (await ProviderIdOf(userId, ct) is not { } providerId) return null;
        var exception = new AvailabilityException
        {
            ProviderId = providerId,
            Date = request.Date,
            Type = request.Type,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Reason = request.Reason?.Trim()
        };
        db.AvailabilityExceptions.Add(exception);
        await db.SaveChangesAsync(ct);
        return exception;
    }

    public async Task<bool> DeleteExceptionAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var providerId = await ProviderIdOf(userId, ct);
        if (providerId is null) return false;
        var exception = await db.AvailabilityExceptions
            .FirstOrDefaultAsync(e => e.Id == id && e.ProviderId == providerId, ct);
        if (exception is null) return false;
        db.AvailabilityExceptions.Remove(exception);
        await db.SaveChangesAsync(ct);
        return true;
    }

    // ── Helpers + mapping ─────────────────────────────────────────────────────────────────────
    private async Task<AvailabilityRule?> FindOwnedRuleAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var providerId = await ProviderIdOf(userId, ct);
        if (providerId is null) return null;
        return await db.AvailabilityRules.FirstOrDefaultAsync(r => r.Id == id && r.ProviderId == providerId, ct);
    }

    private Task<Guid?> ProviderIdOf(Guid userId, CancellationToken ct) =>
        db.ProviderProfiles.Where(p => p.UserId == userId).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);

    public static RuleDto ToDto(AvailabilityRule r) =>
        new(r.Id, r.DayOfWeek, r.StartTime, r.EndTime, r.TimeZone, r.IsActive);

    public static ExceptionDto ToDto(AvailabilityException e) =>
        new(e.Id, e.Date, e.Type, e.StartTime, e.EndTime, e.Reason);
}
