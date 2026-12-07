using Vista.Core.Models.Base;

namespace Vista.Core.Models;

/// <summary>
/// TR: Zamanlanmış hatırlatma. Arka plan servisi zamanı gelenleri e-posta ile bildirir.
/// DE: Geplante Erinnerung. Der Hintergrunddienst benachrichtigt fällige Einträge per E-Mail.
/// </summary>
public class Erinnerung : MandantEntity
{
    public string Titel { get; set; } = string.Empty;
    public string Beschreibung { get; set; } = string.Empty;
    public DateTime FaelligAm { get; set; }

    public string? EmpfaengerEmail { get; set; }
    public string? BenutzerId { get; set; }

    public bool IstErledigt { get; set; }
    public DateTime? ErledigtAm { get; set; }
    public string? Fehler { get; set; }
}
