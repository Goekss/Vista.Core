using FluentValidation;
using Vista.Core.DTOs.Benutzer;

namespace Vista.Core.Validators.Benutzer;

public class BenutzerCreateDtoValidator : AbstractValidator<BenutzerCreateDto>
{
    public BenutzerCreateDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Passwort).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.Vorname).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nachname).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RufNummer).MaximumLength(50);
        RuleFor(x => x.Abteilung).MaximumLength(100);
        RuleFor(x => x.Rolle).MaximumLength(50);
    }
}
