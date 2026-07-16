using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Api.Infrastructure.Paystack;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Providers;

/// <summary>
/// The Providers domain service: becoming a provider (payout onboarding via a Paystack transfer
/// recipient, §5.3) and reading/updating the profile. The provider is always resolved by
/// <c>userId</c> (from the token's <c>sub</c>) — never a client-sent id — so it works the instant a
/// user becomes a provider, before their access token carries the <c>provider</c> claim.
/// </summary>
public sealed class ProviderService(AppDbContext db, PaystackClient paystack, IOptions<PaystackOptions> options, ILogger<ProviderService> logger)
{
    private readonly PaystackOptions _options = options.Value;

    public Task<IReadOnlyList<PaystackBank>> ListBanksAsync(CancellationToken ct) =>
        paystack.ListBanksAsync(_options.Currency, ct);

    /// <summary>
    /// Set up (or replace) the provider's payout account. Creates the <see cref="ProviderProfile"/>
    /// on first call (become-a-provider), creates a Paystack transfer recipient, and flips the
    /// status to Active once payout-ready. Throws <see cref="PaystackException"/> if Paystack
    /// rejects the bank details.
    /// </summary>
    public async Task<ProviderProfile> SetupPayoutAsync(Guid userId, PayoutAccountRequest request, CancellationToken ct)
    {
        var profile = await db.ProviderProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null)
        {
            profile = new ProviderProfile { UserId = userId, DisplayName = request.DisplayName.Trim() };
            db.ProviderProfiles.Add(profile);
        }
        else
        {
            profile.DisplayName = request.DisplayName.Trim();
        }

        // Best-effort account-name resolution (SA); the recipient name falls back to the display name.
        var recipientName = profile.DisplayName;
        try
        {
            var resolved = await paystack.ResolveAccountAsync(request.AccountNumber, request.BankCode, ct);
            if (!string.IsNullOrWhiteSpace(resolved.AccountName))
                recipientName = resolved.AccountName!;
        }
        catch (PaystackException ex)
        {
            logger.LogInformation("Account resolve unavailable ({Message}); proceeding without it.", ex.Message);
        }

        var recipient = await paystack.CreateTransferRecipientAsync(
            new CreateRecipientRequest("basa", recipientName, request.AccountNumber, request.BankCode, _options.Currency),
            ct);

        profile.PaystackRecipientCode = recipient.RecipientCode;
        profile.BankCode = request.BankCode;
        profile.BankName = recipient.Details?.BankName ?? request.BankName;
        profile.AccountNumberLast4 = request.AccountNumber.Length >= 4
            ? request.AccountNumber[^4..]
            : request.AccountNumber;
        profile.AccountName = recipient.Details?.AccountName ?? recipientName;

        if (profile.Status == ProviderStatus.Onboarding)
            profile.Status = ProviderStatus.Active;

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Provider {UserId} payout-ready (recipient {Recipient})", userId, recipient.RecipientCode);
        return profile;
    }

    public Task<ProviderProfile?> GetProfileAsync(Guid userId, CancellationToken ct) =>
        db.ProviderProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task<ProviderProfile?> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct)
    {
        var profile = await db.ProviderProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null)
            return null;

        profile.DisplayName = request.DisplayName.Trim();
        profile.Bio = request.Bio?.Trim();
        profile.Category = request.Category?.Trim();
        profile.Location = request.Location?.Trim();
        profile.DefaultBookingMode = request.DefaultBookingMode;
        await db.SaveChangesAsync(ct);
        return profile;
    }

    // ── Mapping ───────────────────────────────────────────────────────────────────────────────
    public static ProviderProfileDto ToDto(ProviderProfile p) => new(
        p.Id, p.DisplayName, p.Bio, p.Category, p.Location, p.DefaultBookingMode,
        p.Status.ToString(), p.AvgRating, p.ReviewCount, p.IsPayoutReady,
        p.IsPayoutReady ? new PayoutAccountDto(p.BankName, p.AccountNumberLast4, p.AccountName) : null);

    public static ProviderStatusDto ToStatus(ProviderProfile p) => new(
        p.Status.ToString(), p.IsPayoutReady, ProfileComplete(p));

    /// <summary>Enough profile filled in to look complete in discovery — name + category.</summary>
    private static bool ProfileComplete(ProviderProfile p) =>
        !string.IsNullOrWhiteSpace(p.DisplayName) && !string.IsNullOrWhiteSpace(p.Category);
}
