using FluentValidation;

namespace ServiceMarketplace.Api.Catalog;

public sealed class CreateServiceRequestValidator : AbstractValidator<CreateServiceRequest>
{
    public CreateServiceRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 1440);
        RuleFor(x => x.Price).GreaterThan(0m).LessThanOrEqualTo(1_000_000m);
        RuleFor(x => x.BookingMode).IsInEnum().When(x => x.BookingMode is not null);
    }
}

public sealed class UpdateServiceRequestValidator : AbstractValidator<UpdateServiceRequest>
{
    public UpdateServiceRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 1440);
        RuleFor(x => x.Price).GreaterThan(0m).LessThanOrEqualTo(1_000_000m);
        RuleFor(x => x.BookingMode).IsInEnum();
    }
}
