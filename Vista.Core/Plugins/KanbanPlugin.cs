using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Vista.Core.Data;
using Vista.Core.Services.ChatBot;

namespace Vista.Core.Plugins;

public class KanbanPlugin
{
    private readonly VikaAktionsService _aktionsService;
    private readonly AppDbContext _db;
    private readonly VikaKontext _kontext;

    public KanbanPlugin(VikaAktionsService aktionsService, AppDbContext db, VikaKontext kontext)
    {
        _aktionsService = aktionsService;
        _db = db;
        _kontext = kontext;
    }

    [KernelFunction("kanban_board_erstellen")]
    [Description("Erstellt ein neues Kanban-Projekt (Board) für einen Kunden. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> BoardErstellen(
        [Description("Name des Projekts/Boards")] string projektName,
        [Description("Name des Kunden, zu dem das Board gehört")] string? kundeName = null,
        [Description("Optionale Beschreibung")] string? beschreibung = null,
        [Description("Optionale erste Aufgaben, mit Semikolon getrennt")] string? aufgaben = null,
        CancellationToken cancellationToken = default)
    {
        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");

        var kunden = _db.Kunden.Where(k => !k.IstGeloescht);
        var kunde = string.IsNullOrWhiteSpace(kundeName)
            ? null
            : await kunden.FirstOrDefaultAsync(k => k.Unternehmen.Contains(kundeName.Trim()), cancellationToken);

        if (kunde is null)
        {
            var kandidaten = await kunden
                .OrderBy(k => k.Unternehmen)
                .Take(5)
                .Select(k => k.Unternehmen)
                .ToListAsync(cancellationToken);

            return kandidaten.Count == 0
                ? "Es existiert noch kein Kunde. Bitte lege zuerst einen Kunden an."
                : $"Kunde '{kundeName}' wurde nicht gefunden. Verfügbare Kunden: {string.Join(", ", kandidaten)}. Bitte nenne den Kunden erneut.";
        }

        var liste = string.IsNullOrWhiteSpace(aufgaben)
            ? null
            : aufgaben.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.KanbanBoardErstellen,
            $"Kanban-Board '{projektName}' für Kunde '{kunde.Unternehmen}' erstellen",
            new KanbanBoardParameter(projektName, beschreibung, liste, kunde.Id),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }

    [KernelFunction("kanban_aufgabe_erstellen")]
    [Description("Erstellt eine Aufgabe auf einem bestehenden Kanban-Board. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> AufgabeErstellen(
        [Description("Projekt-ID (GUID) des Boards")] string projektId,
        [Description("Titel der Aufgabe")] string titel,
        [Description("Spalte: Backlog, InArbeit oder Erledigt")] string? spalte = null,
        [Description("Optionale Beschreibung")] string? beschreibung = null,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(projektId, out var id))
            return "Ungültige Projekt-ID.";

        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");
        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.KanbanAufgabeErstellen,
            $"Kanban-Aufgabe '{titel}' erstellen",
            new KanbanAufgabeParameter(id, titel, spalte, beschreibung, null, null),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }

    [KernelFunction("kanban_board_lesen")]
    [Description("Listet die Aufgaben eines Kanban-Boards anhand der Projekt-ID auf.")]
    public async Task<string> BoardLesen(
        [Description("Projekt-ID (GUID) des Boards")] string projektId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(projektId, out var id))
            return "Ungültige Projekt-ID.";

        var aufgaben = await _db.KanbanAufgaben
            .Where(a => a.ProjektId == id && !a.IstGeloescht)
            .OrderBy(a => a.Spalte)
            .ThenBy(a => a.Position)
            .Take(50)
            .Select(a => new { a.Titel, a.Spalte, a.ZugewiesenAnId, a.FaelligAm })
            .ToListAsync(cancellationToken);

        if (aufgaben.Count == 0)
            return "Keine Aufgaben gefunden.";

        return string.Join("\n", aufgaben.Select(a =>
            $"• [{a.Spalte}] {a.Titel}{(a.ZugewiesenAnId is null ? string.Empty : $" | {a.ZugewiesenAnId}")}{(a.FaelligAm is null ? string.Empty : $" | {a.FaelligAm:dd.MM.yyyy}")}"));
    }
}
