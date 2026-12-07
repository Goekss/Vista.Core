using FluentValidation;
using Vista.Core.DTOs.Abonnement;

namespace Vista.Core.Validators.Abonnement;

public class AbonnementRequestDtoValidator : AbstractValidator<AbonnementRequestDto>
{
    public AbonnementRequestDtoValidator()
    {
        RuleFor(x => x.Plan).IsInEnum();
        RuleFor(x => x.PlanName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Preis).GreaterThanOrEqualTo(0).LessThanOrEqualTo(100_000m);
        RuleFor(x => x.StartDatum).NotEmpty();
        RuleFor(x => x.EndDatum)
            .GreaterThanOrEqualTo(x => x.StartDatum)
            .When(x => x.EndDatum.HasValue);
    }
}
