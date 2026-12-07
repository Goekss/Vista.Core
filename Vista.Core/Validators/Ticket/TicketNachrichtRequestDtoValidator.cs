using FluentValidation;
using Vista.Core.DTOs.Ticket;

namespace Vista.Core.Validators.Ticket;

public class TicketNachrichtRequestDtoValidator : AbstractValidator<TicketNachrichtRequestDto>
{
    public TicketNachrichtRequestDtoValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.Inhalt).NotEmpty().MaximumLength(4000);
    }
}
