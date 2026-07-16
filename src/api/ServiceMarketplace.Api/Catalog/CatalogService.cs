using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Common;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Catalog;

/// <summary>
/// The Catalog domain service: a provider's services. Writes resolve the provider by <c>userId</c>
/// (never a client-sent id) and are owner-scoped; creation is gated on being payout-ready (§7.5).
/// Services soft-delete via <see cref="Service.IsActive"/> so historical bookings keep a live
/// reference (financial-retention rule).
/// </summary>
public sealed class CatalogService(AppDbContext db)
{
    public async Task<(ProviderWriteGate Gate, Service? Service)> CreateAsync(
        Guid userId, CreateServiceRequest request, CancellationToken ct)
    {
        var profile = await db.ProviderProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null) return (ProviderWriteGate.NotProvider, null);
        if (!profile.IsPayoutReady) return (ProviderWriteGate.NotPayoutReady, null);

        var currency = await db.PlatformSettings.Select(s => s.Currency).FirstOrDefaultAsync(ct) ?? "ZAR";
        var service = new Service
        {
            ProviderId = profile.Id,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Category = request.Category?.Trim(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price,
            Currency = currency,
            BookingMode = request.BookingMode ?? profile.DefaultBookingMode,
            IsActive = true
        };
        db.Services.Add(service);
        await db.SaveChangesAsync(ct);
        return (ProviderWriteGate.Ok, service);
    }

    public async Task<Service?> UpdateAsync(Guid userId, Guid serviceId, UpdateServiceRequest request, CancellationToken ct)
    {
        var service = await FindOwnedAsync(userId, serviceId, ct);
        if (service is null) return null;

        service.Title = request.Title.Trim();
        service.Description = request.Description?.Trim();
        service.Category = request.Category?.Trim();
        service.DurationMinutes = request.DurationMinutes;
        service.Price = request.Price;
        service.BookingMode = request.BookingMode;
        service.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return service;
    }

    /// <summary>Soft-delete (deactivate). Idempotent; false when not found/owned.</summary>
    public async Task<bool> DeactivateAsync(Guid userId, Guid serviceId, CancellationToken ct)
    {
        var service = await FindOwnedAsync(userId, serviceId, ct);
        if (service is null) return false;
        service.IsActive = false;
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>The caller's own services, active and inactive (for the dashboard).</summary>
    public async Task<IReadOnlyList<Service>> ListMineAsync(Guid userId, CancellationToken ct)
    {
        var providerId = await ProviderIdOf(userId, ct);
        if (providerId is null) return [];
        return await db.Services.AsNoTracking()
            .Where(s => s.ProviderId == providerId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
    }

    /// <summary>Public read — active services only.</summary>
    public Task<Service?> GetActivePublicAsync(Guid serviceId, CancellationToken ct) =>
        db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive, ct);

    private async Task<Service?> FindOwnedAsync(Guid userId, Guid serviceId, CancellationToken ct)
    {
        var providerId = await ProviderIdOf(userId, ct);
        if (providerId is null) return null;
        return await db.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.ProviderId == providerId, ct);
    }

    private Task<Guid?> ProviderIdOf(Guid userId, CancellationToken ct) =>
        db.ProviderProfiles.Where(p => p.UserId == userId).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);

    public static ServiceDto ToDto(Service s) => new(
        s.Id, s.ProviderId, s.Title, s.Description, s.Category, s.DurationMinutes,
        s.Price, s.Currency, s.BookingMode, s.IsActive);
}
