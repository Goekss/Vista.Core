using FluentValidation;
using Vista.Core.DTOs.Benutzer;

namespace Vista.Core.Validators.Benutzer;

public class BenutzerUpdateDtoValidator : AbstractValidator<BenutzerUpdateDto>
{
    public BenutzerUpdateDtoValidator()
    {
        RuleFor(x => x.Vorname).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nachname).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RufNummer).MaximumLength(50);
        RuleFor(x => x.Abteilung).MaximumLength(100);
        RuleFor(x => x.Rolle).MaximumLength(50);
        RuleFor(x => x.Hinweise).MaximumLength(2000);
    }
}
