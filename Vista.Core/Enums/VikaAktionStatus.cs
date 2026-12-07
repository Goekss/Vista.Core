namespace Vista.Core.Enums;

/// <summary>
/// TR: ViKa'nın önerdiği yazma işleminin onay yaşam döngüsü.
/// DE: Freigabe-Lebenszyklus einer von ViKa vorgeschlagenen Schreibaktion.
/// </summary>
public enum VikaAktionStatus
{
    Offen,
    Bestaetigt,
    Abgelehnt,
    Ausgefuehrt,
    Fehlgeschlagen
}
