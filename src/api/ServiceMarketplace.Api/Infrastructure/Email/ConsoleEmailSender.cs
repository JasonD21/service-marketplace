using ServiceMarketplace.Api.Identity;

namespace ServiceMarketplace.Api.Infrastructure.Email;

/// <summary>
/// Dev/local email sink: logs the magic link instead of sending it, so the whole auth round-trip
/// is exercisable without a Resend API key or a verified domain. Registered whenever
/// <c>Resend:ApiKey</c> is absent.
/// </summary>
public sealed class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendMagicLinkAsync(string toEmail, string link, MagicLinkPurpose purpose, CancellationToken ct)
    {
        logger.LogInformation(
            "[dev-email] Magic link ({Purpose}) for {Email}:\n  {Link}", purpose, toEmail, link);
        return Task.CompletedTask;
    }
}
