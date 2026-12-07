namespace Vista.Core.DTOs.Filiale;

public class FilialeRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Adresse { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public Guid KundeId { get; set; }
}

public class FilialeResponseDto : FilialeRequestDto
{
    public Guid Id { get; set; }
    public Guid MandantId { get; set; }
    public string KundeName { get; set; } = string.Empty;
    public int AnsprechpartnerAnzahl { get; set; }
}
