using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Availability;
using ServiceMarketplace.Api.Bookings;
using ServiceMarketplace.Api.Catalog;
using ServiceMarketplace.Api.Common;
using ServiceMarketplace.Api.Infrastructure.Persistence;
using ServiceMarketplace.Api.Platform;

namespace ServiceMarketplace.Api.Providers;

/// <summary>
/// The public, anonymous discovery surface (§7.5): browse/search providers, provider + service
/// detail, and live availability. Only <see cref="ProviderStatus.Active"/> providers with at least
/// one active service are discoverable. Returning <c>null</c> means "not found / not public".
/// </summary>
public sealed class DiscoveryService(AppDbContext db)
{
    public async Task<PagedResult<ProviderCardDto>> BrowseAsync(
        string? category, string? q, int limit, int offset, CancellationToken ct)
    {
        var query = db.ProviderProfiles.AsNoTracking()
            .Where(p => p.Status == ProviderStatus.Active
                        && db.Services.Any(s => s.ProviderId == p.Id && s.IsActive));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.DisplayName, term) ||
                (p.Bio != null && EF.Functions.ILike(p.Bio, term)));
        }

        var total = await query.CountAsync(ct);
        var page = await query
            .OrderByDescending(p => p.AvgRating).ThenBy(p => p.DisplayName)
            .Skip(offset).Take(limit)
            .Select(p => new ProviderCardDto(
                p.Id, p.DisplayName, p.Category, p.Location, p.AvgRating, p.ReviewCount,
                db.Services.Count(s => s.ProviderId == p.Id && s.IsActive),
                db.Services.Where(s => s.ProviderId == p.Id && s.IsActive).Min(s => (decimal?)s.Price),
                "ZAR"))
            .ToListAsync(ct);

        return new PagedResult<ProviderCardDto>(page, total, limit, offset);
    }

    public async Task<ProviderDetailDto?> GetProviderAsync(Guid id, CancellationToken ct)
    {
        var p = await db.ProviderProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == ProviderStatus.Active, ct);
        return p is null ? null : new ProviderDetailDto(
            p.Id, p.DisplayName, p.Bio, p.Category, p.Location, p.AvgRating, p.ReviewCount);
    }

    public async Task<IReadOnlyList<ServiceDto>?> GetProviderServicesAsync(Guid id, CancellationToken ct)
    {
        var isPublic = await db.ProviderProfiles.AnyAsync(x => x.Id == id && x.Status == ProviderStatus.Active, ct);
        if (!isPublic) return null;
        var services = await db.Services.AsNoTracking()
            .Where(s => s.ProviderId == id && s.IsActive)
            .OrderBy(s => s.Title)
            .ToListAsync(ct);
        return services.Select(CatalogService.ToDto).ToList();
    }

    /// <summary>Live slots for a provider+service over a date range (§6.2). Null if the service
    /// isn't a bookable, active service of that provider.</summary>
    public async Task<IReadOnlyList<SlotDto>?> GetAvailabilityAsync(
        Guid providerId, Guid serviceId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var service = await db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.ProviderId == providerId && s.IsActive, ct);
        if (service is null) return null;

        var settings = await db.PlatformSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? new PlatformSettings();

        // Bound the iteration window to [today, horizon]; the generator does the precise instant math.
        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc);
        var horizon = DateOnly.FromDateTime(nowUtc.AddDays(settings.MaxHorizonDays));
        if (from < today) from = today;
        if (to > horizon) to = horizon;
        if (to < from) return [];

        var rules = await db.AvailabilityRules.AsNoTracking()
            .Where(r => r.ProviderId == providerId && r.IsActive).ToListAsync(ct);
        var exceptions = await db.AvailabilityExceptions.AsNoTracking()
            .Where(e => e.ProviderId == providerId && e.Date >= from && e.Date <= to).ToListAsync(ct);

        // Active bookings overlapping the window (± a day for timezone slack).
        var rangeStart = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc).AddDays(-1);
        var rangeEnd = DateTime.SpecifyKind(to.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc).AddDays(1);
        var bookings = await db.Bookings.AsNoTracking()
            .Where(b => b.ProviderId == providerId
                        && (b.Status == BookingStatus.PendingApproval || b.Status == BookingStatus.Confirmed)
                        && b.StartUtc < rangeEnd && b.EndUtc > rangeStart)
            .Select(b => new { b.StartUtc, b.EndUtc })
            .ToListAsync(ct);

        return SlotGenerator.Generate(
            service.DurationMinutes, rules, exceptions,
            bookings.Select(b => (b.StartUtc, b.EndUtc)).ToList(),
            from, to, nowUtc, settings.MinLeadTimeMinutes, settings.MaxHorizonDays);
    }
}
