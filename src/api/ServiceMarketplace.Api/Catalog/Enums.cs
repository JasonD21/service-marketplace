namespace ServiceMarketplace.Api.Catalog;

/// <summary>Billing cadence of a membership plan. Monthly only in v1. Persisted as a string.</summary>
public enum MembershipInterval
{
    Monthly
}

/// <summary>Which of a provider's services a membership plan's credits apply to.</summary>
public enum MembershipScope
{
    AllServices,
    Category,
    SpecificServices
}
