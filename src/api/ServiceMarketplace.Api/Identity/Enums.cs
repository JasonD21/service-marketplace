namespace ServiceMarketplace.Api.Identity;

/// <summary>Why a magic-link token was issued. Persisted as a string.</summary>
public enum MagicLinkPurpose
{
    Signup,
    Login
}
