namespace Vista.Core.DTOs.ChatBot;

public class VikaAktionDto
{
    public Guid Id { get; set; }
    public string Typ { get; set; } = string.Empty;
    public string Beschreibung { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? VorgeschlagenVon { get; set; }
    public DateTime VorgeschlagenAm { get; set; }
    public DateTime? EntschiedenAm { get; set; }
    public DateTime? AusgefuehrtAm { get; set; }
    public string? Ergebnis { get; set; }
    public string? Fehler { get; set; }
}

public class VikaAktionErgebnisDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool Erfolgreich { get; set; }
    public string Nachricht { get; set; } = string.Empty;
}
