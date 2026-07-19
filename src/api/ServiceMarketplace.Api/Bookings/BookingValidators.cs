using FluentValidation;

namespace ServiceMarketplace.Api.Bookings;

public sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.StartUtc)
            .GreaterThan(_ => DateTime.UtcNow)
            .WithMessage("The slot must be in the future.");
        RuleFor(x => x.CustomerNote).MaximumLength(500);
    }
}

public sealed class CancelBookingRequestValidator : AbstractValidator<CancelBookingRequest>
{
    public CancelBookingRequestValidator() =>
        RuleFor(x => x.Reason).MaximumLength(200);
}
