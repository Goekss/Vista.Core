using Vista.Core.Enums;
using Vista.Core.Models.Base;

namespace Vista.Core.Models;

/// <summary>
/// TR: ViKa'nın yazma işlemleri (kanban, rapor, mail, hatırlatma, toplantı) doğrudan çalıştırılmaz;
///     önce burada "onay bekleyen" kayıt olarak saklanır. Kullanıcı onaylayınca handler çalışır.
/// DE: Schreibaktionen von ViKa (Kanban, Bericht, Mail, Erinnerung, Termin) werden nicht direkt
///     ausgeführt, sondern als "freigabepflichtig" gespeichert. Erst die Freigabe startet den Handler.
/// </summary>
public class VikaAktion : MandantEntity
{
    public string Typ { get; set; } = string.Empty;
    public string Beschreibung { get; set; } = string.Empty;
    public string ParameterJson { get; set; } = "{}";
    public VikaAktionStatus Status { get; set; } = VikaAktionStatus.Offen;

    public string? VorgeschlagenVon { get; set; }
    public DateTime VorgeschlagenAm { get; set; } = DateTime.UtcNow;

    public string? EntschiedenVon { get; set; }
    public DateTime? EntschiedenAm { get; set; }
    public DateTime? AusgefuehrtAm { get; set; }

    public string? Ergebnis { get; set; }
    public string? Fehler { get; set; }
}
