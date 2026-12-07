using Vista.Core.Models.Base;

namespace Vista.Core.Models;

/// <summary>
/// TR: Kanban panosundaki tek bir görev.
/// DE: Einzelne Aufgabe auf einem Kanban-Board.
/// </summary>
public class KanbanAufgabe : MandantEntity
{
    public Guid ProjektId { get; set; }
    public Projekt? Projekt { get; set; }

    public string Titel { get; set; } = string.Empty;
    public string Beschreibung { get; set; } = string.Empty;

    /// <summary>Backlog | InArbeit | Erledigt</summary>
    public string Spalte { get; set; } = KanbanSpalten.Backlog;
    public int Position { get; set; }

    public string? ZugewiesenAnId { get; set; }
    public Benutzer? ZugewiesenAn { get; set; }

    public DateTime? FaelligAm { get; set; }
}

public static class KanbanSpalten
{
    public const string Backlog = "Backlog";
    public const string InArbeit = "InArbeit";
    public const string Erledigt = "Erledigt";

    public static readonly string[] Alle = [Backlog, InArbeit, Erledigt];
}
