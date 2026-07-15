using FluentValidation;

namespace ServiceMarketplace.Api.Identity;

public sealed class MagicLinkRequestValidator : AbstractValidator<MagicLinkRequest>
{
    public MagicLinkRequestValidator() =>
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
}

public sealed class MagicLinkVerifyRequestValidator : AbstractValidator<MagicLinkVerifyRequest>
{
    public MagicLinkVerifyRequestValidator() =>
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
}

public sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator() =>
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
}

public sealed class LogoutRequestValidator : AbstractValidator<LogoutRequest>
{
    public LogoutRequestValidator() =>
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
}

public sealed class DemoLoginRequestValidator : AbstractValidator<DemoLoginRequest>
{
    public DemoLoginRequestValidator() =>
        RuleFor(x => x.Persona)
            .NotEmpty()
            .Must(p => p is "customer" or "provider" or "admin")
            .WithMessage("Persona must be one of: customer, provider, admin.");
}
