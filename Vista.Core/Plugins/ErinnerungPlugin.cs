using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Vista.Core.Data;
using Vista.Core.Services.ChatBot;

namespace Vista.Core.Plugins;

public class ErinnerungPlugin
{
    private readonly VikaAktionsService _aktionsService;
    private readonly AppDbContext _db;
    private readonly VikaKontext _kontext;

    public ErinnerungPlugin(VikaAktionsService aktionsService, AppDbContext db, VikaKontext kontext)
    {
        _aktionsService = aktionsService;
        _db = db;
        _kontext = kontext;
    }

    [KernelFunction("erinnerung_erstellen")]
    [Description("Erstellt eine zeitgesteuerte Erinnerung. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> ErinnerungErstellen(
        [Description("Titel der Erinnerung")] string titel,
        [Description("Fälligkeit, z. B. 2026-05-01 09:30")] string faelligAm,
        [Description("Optionale Beschreibung")] string? beschreibung = null,
        [Description("Optionale Empfänger-E-Mail")] string? empfaengerEmail = null,
        CancellationToken cancellationToken = default)
    {
        if (!VikaPluginHilfen.TryParseZeitpunkt(faelligAm, out var zeit))
            return "Ungültiges Datum. Bitte Format 'yyyy-MM-dd HH:mm' verwenden.";

        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");
        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.ErinnerungErstellen,
            $"Erinnerung '{titel}' für {zeit:dd.MM.yyyy HH:mm} erstellen",
            new ErinnerungParameter(titel, zeit, beschreibung, empfaengerEmail),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }

    [KernelFunction("erinnerung_liste")]
    [Description("Listet offene Erinnerungen des Mandanten auf.")]
    public async Task<string> ErinnerungListe(CancellationToken cancellationToken = default)
    {
        var erinnerungen = await _db.Erinnerungen
            .Where(e => !e.IstErledigt)
            .OrderBy(e => e.FaelligAm)
            .Take(20)
            .Select(e => new { e.Titel, e.FaelligAm })
            .ToListAsync(cancellationToken);

        if (erinnerungen.Count == 0)
            return "Keine offenen Erinnerungen vorhanden.";

        return string.Join("\n", erinnerungen.Select(e => $"• {e.Titel} | {e.FaelligAm:dd.MM.yyyy HH:mm}"));
    }
}
