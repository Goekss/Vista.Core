using FluentValidation;
using Vista.Core.DTOs.Filiale;

namespace Vista.Core.Validators.Filiale;

public class FilialeRequestDtoValidator : AbstractValidator<FilialeRequestDto>
{
    public FilialeRequestDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Adresse).MaximumLength(500);
        RuleFor(x => x.Telefon).MaximumLength(50);
        RuleFor(x => x.KundeId)
            .NotEmpty()
            .WithMessage("Eine Filiale muss einem Kunden zugeordnet sein.");
    }
}
