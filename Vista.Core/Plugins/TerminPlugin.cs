using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Vista.Core.Data;
using Vista.Core.Services.ChatBot;

namespace Vista.Core.Plugins;

public class TerminPlugin
{
    private readonly VikaAktionsService _aktionsService;
    private readonly AppDbContext _db;
    private readonly VikaKontext _kontext;

    public TerminPlugin(VikaAktionsService aktionsService, AppDbContext db, VikaKontext kontext)
    {
        _aktionsService = aktionsService;
        _db = db;
        _kontext = kontext;
    }

    [KernelFunction("toplanti_olustur")]
    [Description("Organisiert einen Termin/ein Meeting und legt automatisch eine Erinnerung an. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> ToplantiOlustur(
        [Description("Titel des Termins")] string titel,
        [Description("Startzeit, z. B. 2026-05-01 09:30")] string startAm,
        [Description("Dauer in Minuten")] int dauerMinuten = 30,
        [Description("Optionale Teilnehmer (E-Mails, kommagetrennt)")] string? teilnehmer = null,
        [Description("Optionaler Ort oder Link")] string? ort = null,
        CancellationToken cancellationToken = default)
    {
        if (!VikaPluginHilfen.TryParseZeitpunkt(startAm, out var zeit))
            return "Ungültige Startzeit. Bitte Format 'yyyy-MM-dd HH:mm' verwenden.";

        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");
        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.TerminErstellen,
            $"Termin '{titel}' am {zeit:dd.MM.yyyy HH:mm} erstellen",
            new TerminParameter(titel, zeit, dauerMinuten, teilnehmer, ort, null),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }

    [KernelFunction("termin_liste")]
    [Description("Listet die kommenden Termine des Mandanten auf.")]
    public async Task<string> TerminListe(CancellationToken cancellationToken = default)
    {
        var termine = await _db.Termine
            .Where(t => !t.IstGeloescht)
            .OrderBy(t => t.StartAm)
            .Take(20)
            .Select(t => new { t.Titel, t.StartAm, t.DauerMinuten, t.Ort })
            .ToListAsync(cancellationToken);

        if (termine.Count == 0)
            return "Keine Termine vorhanden.";

        return string.Join("\n", termine.Select(t =>
            $"• {t.Titel} | {t.StartAm:dd.MM.yyyy HH:mm} ({t.DauerMinuten} Min.){(string.IsNullOrWhiteSpace(t.Ort) ? string.Empty : $" | {t.Ort}")}"));
    }
}
