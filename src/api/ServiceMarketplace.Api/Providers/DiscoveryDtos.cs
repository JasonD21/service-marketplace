namespace ServiceMarketplace.Api.Providers;

/// <summary>A provider as it appears in the public browse grid.</summary>
public sealed record ProviderCardDto(
    Guid Id,
    string DisplayName,
    string? Category,
    string? Location,
    double AvgRating,
    int ReviewCount,
    int ServiceCount,
    decimal? FromPrice,
    string Currency);

/// <summary>Public provider detail (no payout/PII).</summary>
public sealed record ProviderDetailDto(
    Guid Id,
    string DisplayName,
    string? Bio,
    string? Category,
    string? Location,
    double AvgRating,
    int ReviewCount);
