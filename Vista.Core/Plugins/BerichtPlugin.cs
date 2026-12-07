using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Vista.Core.Data;
using Vista.Core.Services.ChatBot;

namespace Vista.Core.Plugins;

public class BerichtPlugin
{
    private readonly VikaAktionsService _aktionsService;
    private readonly AppDbContext _db;
    private readonly VikaKontext _kontext;

    public BerichtPlugin(VikaAktionsService aktionsService, AppDbContext db, VikaKontext kontext)
    {
        _aktionsService = aktionsService;
        _db = db;
        _kontext = kontext;
    }

    [KernelFunction("bericht_erstellen")]
    [Description("Erstellt einen Textbericht aus den gelieferten Inhalten. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> BerichtErstellen(
        [Description("Titel des Berichts")] string titel,
        [Description("Berichtsinhalt in Markdown")] string inhalt,
        [Description("Optionale Version, z. B. v1")] string? version = null,
        CancellationToken cancellationToken = default)
    {
        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");
        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.BerichtErstellen,
            $"Bericht '{titel}' erstellen",
            new BerichtParameter(titel, inhalt, version),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }

    [KernelFunction("bericht_liste")]
    [Description("Listet die vorhandenen Berichte des Mandanten auf.")]
    public async Task<string> BerichtListe(CancellationToken cancellationToken = default)
    {
        var berichte = await _db.Berichte
            .Where(b => !b.IstGeloescht)
            .OrderByDescending(b => b.HochgeladenAm)
            .Take(20)
            .Select(b => new { b.Titel, b.Version, b.HochgeladenAm })
            .ToListAsync(cancellationToken);

        if (berichte.Count == 0)
            return "Keine Berichte vorhanden.";

        return string.Join("\n", berichte.Select(b =>
            $"• {b.Titel} ({b.Version}) | {b.HochgeladenAm:dd.MM.yyyy}"));
    }
}
