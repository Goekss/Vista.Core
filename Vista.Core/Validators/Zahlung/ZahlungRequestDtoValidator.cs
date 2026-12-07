using FluentValidation;
using Vista.Core.DTOs.Zahlung;

namespace Vista.Core.Validators.Zahlung;

public class ZahlungRequestDtoValidator : AbstractValidator<ZahlungRequestDto>
{
    public ZahlungRequestDtoValidator()
    {
        RuleFor(x => x.Betrag)
            .GreaterThan(0)
            .LessThanOrEqualTo(10_000_000m);

        RuleFor(x => x.RechnungId)
            .NotEqual(Guid.Empty)
            .When(x => x.RechnungId.HasValue);

        RuleFor(x => x.IBAN)
            .MaximumLength(34)
            .Matches(@"^[A-Za-z]{2}[0-9]{2}[A-Za-z0-9 ]{10,30}$")
            .When(x => !string.IsNullOrWhiteSpace(x.IBAN));

        RuleFor(x => x.Hinweise)
            .MaximumLength(1000);
    }
}
