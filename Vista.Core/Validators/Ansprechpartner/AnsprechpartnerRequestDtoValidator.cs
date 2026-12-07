using FluentValidation;
using Vista.Core.DTOs.Ansprechpartner;

namespace Vista.Core.Validators.Ansprechpartner;

public class AnsprechpartnerRequestDtoValidator : AbstractValidator<AnsprechpartnerRequestDto>
{
    public AnsprechpartnerRequestDtoValidator()
    {
        RuleFor(x => x.KundeId).NotEmpty();
        RuleFor(x => x.FilialeId)
            .NotEqual(Guid.Empty)
            .When(x => x.FilialeId.HasValue);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Telefon).MaximumLength(50);
        RuleFor(x => x.Email)
            .EmailAddress()
            .MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Abteilung).MaximumLength(100);
    }
}
