namespace Vista.Core.DTOs.Ticket;

public class TicketNachrichtRequestDto
{
    public Guid TicketId { get; set; }
    public string Inhalt { get; set; } = string.Empty;
    public bool IstInternNotiz { get; set; }
}
