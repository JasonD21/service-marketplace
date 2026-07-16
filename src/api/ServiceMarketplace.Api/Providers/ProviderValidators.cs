using FluentValidation;

namespace ServiceMarketplace.Api.Providers;

public sealed class PayoutAccountRequestValidator : AbstractValidator<PayoutAccountRequest>
{
    public PayoutAccountRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BankCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.BankName).MaximumLength(100);
        // SA bank account numbers are ~9–11 digits; allow a little slack, digits only.
        RuleFor(x => x.AccountNumber)
            .NotEmpty()
            .Matches(@"^\d{6,11}$")
            .WithMessage("Enter a valid bank account number (digits only).");
    }
}

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.Location).MaximumLength(200);
        RuleFor(x => x.DefaultBookingMode).IsInEnum();
    }
}
