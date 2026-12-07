using Vista.Core.Models.Base;

namespace Vista.Core.Models;

/// <summary>
/// TR: Toplantı/termin kaydı. Oluşturulurken otomatik hatırlatma da eklenir.
/// DE: Termin/Datensatz. Beim Anlegen wird automatisch eine Erinnerung erzeugt.
/// </summary>
public class Termin : MandantEntity
{
    public string Titel { get; set; } = string.Empty;
    public string Beschreibung { get; set; } = string.Empty;
    public DateTime StartAm { get; set; }
    public int DauerMinuten { get; set; } = 30;
    public string? Ort { get; set; }
    public string? Teilnehmer { get; set; }
    public string? OrganisatorId { get; set; }
}
