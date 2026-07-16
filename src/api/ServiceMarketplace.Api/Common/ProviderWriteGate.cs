namespace ServiceMarketplace.Api.Common;

/// <summary>
/// Outcome of resolving the caller (a userId) to a provider for a write that requires being
/// payout-ready (§5.3 / §7.5). Endpoints map it: <c>NotProvider</c> → 404, <c>NotPayoutReady</c> →
/// 403, <c>Ok</c> → proceed. First used by service creation; reused by booking-receiving later.
/// </summary>
public enum ProviderWriteGate
{
    Ok,
    NotProvider,
    NotPayoutReady
}
