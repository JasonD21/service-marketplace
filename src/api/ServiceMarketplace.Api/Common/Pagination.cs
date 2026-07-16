namespace ServiceMarketplace.Api.Common;

/// <summary>Offset/limit page of results with the total for the client to build pagination.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Limit, int Offset);

public static class Pagination
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;

    /// <summary>Clamp client-supplied paging to sane bounds.</summary>
    public static (int Limit, int Offset) Clamp(int? limit, int? offset) =>
        (Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit), Math.Max(offset ?? 0, 0));
}
