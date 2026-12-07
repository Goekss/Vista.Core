using Microsoft.EntityFrameworkCore;
using Vista.Core.Data;
using Vista.Core.Enums;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot.Aktionen;

public class KanbanBoardErstellenHandler : IVikaAktionsHandler
{
    private readonly AppDbContext _db;

    public KanbanBoardErstellenHandler(AppDbContext db) => _db = db;

    public string Typ => VikaAktionTypen.KanbanBoardErstellen;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<KanbanBoardParameter>(aktion);
        if (string.IsNullOrWhiteSpace(p.ProjektName))
            throw new InvalidOperationException("ProjektName fehlt.");
        if (p.KundeId == Guid.Empty)
            throw new InvalidOperationException("KundeId fehlt — ein Board muss einem Kunden zugeordnet sein.");

        var projekt = new Projekt
        {
            MandantId = aktion.MandantId,
            KundeId = p.KundeId,
            Name = p.ProjektName.Trim(),
            Beschreibung = p.Beschreibung ?? string.Empty,
            Startdatum = DateTime.UtcNow.Date,
            Status = ProjektStatus.InBearbeitung.ToString(),
            Prioritaet = TicketPrioritaet.Mittel.ToString()
        };
        _db.Projekte.Add(projekt);

        var aufgaben = (p.Aufgaben ?? new List<string>())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .ToList();

        for (var i = 0; i < aufgaben.Count; i++)
        {
            _db.KanbanAufgaben.Add(new KanbanAufgabe
            {
                MandantId = aktion.MandantId,
                Projekt = projekt,
                Titel = aufgaben[i],
                Spalte = KanbanSpalten.Backlog,
                Position = i
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return $"Kanban-Board '{projekt.Name}' erstellt (Projekt-ID: {projekt.Id}, Aufgaben: {aufgaben.Count}).";
    }
}

public class KanbanAufgabeErstellenHandler : IVikaAktionsHandler
{
    private readonly AppDbContext _db;

    public KanbanAufgabeErstellenHandler(AppDbContext db) => _db = db;

    public string Typ => VikaAktionTypen.KanbanAufgabeErstellen;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<KanbanAufgabeParameter>(aktion);
        if (string.IsNullOrWhiteSpace(p.Titel))
            throw new InvalidOperationException("Titel fehlt.");

        var projekt = await _db.Projekte
            .FirstOrDefaultAsync(x => x.Id == p.ProjektId && !x.IstGeloescht, cancellationToken)
            ?? throw new InvalidOperationException("Projekt nicht gefunden.");

        var spalte = string.IsNullOrWhiteSpace(p.Spalte) ? KanbanSpalten.Backlog : p.Spalte;
        if (!KanbanSpalten.Alle.Contains(spalte, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unbekannte Spalte '{spalte}'.");

        if (!string.IsNullOrWhiteSpace(p.ZugewiesenAnId) &&
            !await _db.MandantBenutzer.AnyAsync(u => u.Id == p.ZugewiesenAnId, cancellationToken))
        {
            throw new InvalidOperationException("Zugewiesener Benutzer gehört nicht zum Mandanten.");
        }

        var position = await _db.KanbanAufgaben
            .Where(a => a.ProjektId == projekt.Id && a.Spalte == spalte)
            .CountAsync(cancellationToken);

        var aufgabe = new KanbanAufgabe
        {
            MandantId = aktion.MandantId,
            ProjektId = projekt.Id,
            Titel = p.Titel.Trim(),
            Beschreibung = p.Beschreibung ?? string.Empty,
            Spalte = spalte,
            Position = position,
            ZugewiesenAnId = p.ZugewiesenAnId,
            FaelligAm = p.FaelligAm
        };

        _db.KanbanAufgaben.Add(aufgabe);
        await _db.SaveChangesAsync(cancellationToken);
        return $"Aufgabe '{aufgabe.Titel}' in Spalte '{aufgabe.Spalte}' erstellt (ID: {aufgabe.Id}).";
    }
}
