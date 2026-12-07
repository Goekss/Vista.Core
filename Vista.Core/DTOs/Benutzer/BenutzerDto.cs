namespace Vista.Core.DTOs.Benutzer;

public class BenutzerCreateDto
{
    public string Email { get; set; } = string.Empty;
    public string Passwort { get; set; } = string.Empty;
    public string Vorname { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public string RufNummer { get; set; } = string.Empty;
    public string Abteilung { get; set; } = string.Empty;
    public string Rolle { get; set; } = string.Empty;
}

public class BenutzerUpdateDto
{
    public string Vorname { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public string RufNummer { get; set; } = string.Empty;
    public string Abteilung { get; set; } = string.Empty;
    public string Rolle { get; set; } = string.Empty;
    public string Hinweise { get; set; } = string.Empty;
}
