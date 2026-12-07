namespace Vista.Core.DTOs.Ansprechpartner;

public class AnsprechpartnerRequestDto
{
    public Guid KundeId { get; set; }
    public Guid? FilialeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Abteilung { get; set; } = string.Empty;
}
