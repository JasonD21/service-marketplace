using ServiceMarketplace.Api.Identity;

namespace ServiceMarketplace.Api.Infrastructure.Email;

/// <summary>
/// Outbound transactional email. Chunk 3 only sends the magic link; later chunks add booking /
/// payout notifications behind the same abstraction. A console implementation covers local dev so
/// the auth flow is verifiable without a Resend domain (§7.2).
/// </summary>
public interface IEmailSender
{
    Task SendMagicLinkAsync(string toEmail, string link, MagicLinkPurpose purpose, CancellationToken ct);
}
