using Microsoft.Extensions.Options;
using Resend;
using ServiceMarketplace.Api.Identity;
using ServiceMarketplace.Api.Infrastructure.Auth;

namespace ServiceMarketplace.Api.Infrastructure.Email;

/// <summary>
/// Sends the magic-link email via Resend's official SDK. Registered only when <c>Resend:ApiKey</c>
/// is configured; otherwise <see cref="ConsoleEmailSender"/> takes over. From-address and TTL copy
/// come from <see cref="AuthOptions"/>.
/// </summary>
public sealed class ResendEmailSender(IResend resend, IOptions<AuthOptions> options) : IEmailSender
{
    private readonly AuthOptions _options = options.Value;

    public async Task SendMagicLinkAsync(string toEmail, string link, MagicLinkPurpose purpose, CancellationToken ct)
    {
        var subject = purpose == MagicLinkPurpose.Signup
            ? "Confirm your email · Service Marketplace"
            : "Your sign-in link · Service Marketplace";

        var message = new EmailMessage
        {
            From = $"{_options.EmailFromName} <{_options.EmailFrom}>",
            Subject = subject,
            HtmlBody = BuildHtml(link)
        };
        message.To.Add(toEmail);

        await resend.EmailSendAsync(message, ct);
    }

    private string BuildHtml(string link) => $"""
        <div style="font-family:system-ui,sans-serif;max-width:480px;margin:0 auto;padding:24px">
          <h1 style="font-size:20px;margin:0 0 16px">Sign in to Service Marketplace</h1>
          <p style="color:#444;margin:0 0 24px">Click the button below to continue. This link is
             single-use and expires in {_options.MagicLinkTtlMinutes} minutes.</p>
          <p style="margin:0 0 24px">
            <a href="{link}" style="display:inline-block;background:#4f46e5;color:#fff;
               text-decoration:none;padding:12px 20px;border-radius:8px;font-weight:600">Sign in</a>
          </p>
          <p style="color:#888;font-size:13px;margin:0">If you didn't request this, you can ignore
             this email.</p>
        </div>
        """;
}
