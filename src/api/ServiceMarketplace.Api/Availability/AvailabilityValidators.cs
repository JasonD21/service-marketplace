using FluentValidation;

namespace ServiceMarketplace.Api.Availability;

public sealed class CreateRuleRequestValidator : AbstractValidator<CreateRuleRequest>
{
    public CreateRuleRequestValidator()
    {
        RuleFor(x => x.DayOfWeek).IsInEnum();
        RuleFor(x => x.TimeZone).NotEmpty().Must(TimeZones.IsValid).WithMessage("Unknown IANA timezone.");
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime).WithMessage("End time must be after start time.");
    }
}

public sealed class UpdateRuleRequestValidator : AbstractValidator<UpdateRuleRequest>
{
    public UpdateRuleRequestValidator()
    {
        RuleFor(x => x.DayOfWeek).IsInEnum();
        RuleFor(x => x.TimeZone).NotEmpty().Must(TimeZones.IsValid).WithMessage("Unknown IANA timezone.");
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime).WithMessage("End time must be after start time.");
    }
}

public sealed class CreateExceptionRequestValidator : AbstractValidator<CreateExceptionRequest>
{
    public CreateExceptionRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Reason).MaximumLength(200);

        // An extra window needs a time range; a blackout may span the whole day (both null).
        When(x => x.Type == AvailabilityExceptionType.ExtraWindow, () =>
        {
            RuleFor(x => x.StartTime).NotNull().WithMessage("An extra window needs a start time.");
            RuleFor(x => x.EndTime).NotNull().WithMessage("An extra window needs an end time.");
        });

        RuleFor(x => x)
            .Must(x => x.StartTime is null || x.EndTime is null || x.EndTime > x.StartTime)
            .WithMessage("End time must be after start time.");
    }
}
