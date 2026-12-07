using System.Text.Json;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot;

/// <summary>
/// TR: Onay katmanındaki aksiyon tipleri. Plugin'ler bu sabitleri kullanır, handler'lar aynı tipi bildirir.
/// DE: Aktionstypen der Freigabeschicht. Plugins nutzen diese Konstanten, Handler melden denselben Typ.
/// </summary>
public static class VikaAktionTypen
{
    public const string KanbanBoardErstellen = "kanban_board_erstellen";
    public const string KanbanAufgabeErstellen = "kanban_aufgabe_erstellen";
    public const string BerichtErstellen = "bericht_erstellen";
    public const string MailSenden = "mail_senden";
    public const string SmsSenden = "sms_senden";
    public const string ErinnerungErstellen = "erinnerung_erstellen";
    public const string TerminErstellen = "termin_erstellen";
}

public static class VikaAktionParameter
{
    private static readonly JsonSerializerOptions Optionen = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string Serialisieren(object parameter) => JsonSerializer.Serialize(parameter, Optionen);

    public static T Lesen<T>(VikaAktion aktion)
    {
        var wert = JsonSerializer.Deserialize<T>(aktion.ParameterJson, Optionen);
        if (wert is null)
            throw new InvalidOperationException($"Parameter der Aktion '{aktion.Typ}' konnten nicht gelesen werden.");

        return wert;
    }
}

public static class VikaAktionsAntwort
{
    /// <summary>
    /// TR: LLM'e dönen metin; işlem yapılmadığını ve onay gerektiğini açıkça belirtir.
    /// DE: Antwort an das LLM; weist klar darauf hin, dass eine Freigabe erforderlich ist.
    /// </summary>
    public static string Vorschlag(Guid aktionId, string beschreibung)
        => $"Freigabe erforderlich: {beschreibung}. Aktions-ID: {aktionId}. " +
           "Es wurde noch nichts ausgeführt; der Benutzer muss die Aktion bestätigen.";
}

public record KanbanBoardParameter(string ProjektName, string? Beschreibung, List<string>? Aufgaben, Guid KundeId);
public record KanbanAufgabeParameter(Guid ProjektId, string Titel, string? Spalte, string? Beschreibung, string? ZugewiesenAnId, DateTime? FaelligAm);
public record BerichtParameter(string Titel, string Inhalt, string? Version);
public record MailParameter(string An, string Betreff, string Inhalt);
public record SmsParameter(string Telefon, string Text);
public record ErinnerungParameter(string Titel, DateTime FaelligAm, string? Beschreibung, string? EmpfaengerEmail);
public record TerminParameter(string Titel, DateTime StartAm, int DauerMinuten, string? Teilnehmer, string? Ort, string? Beschreibung);
