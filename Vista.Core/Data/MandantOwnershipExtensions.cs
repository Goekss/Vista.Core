using Microsoft.EntityFrameworkCore;
using Vista.Core.Models;

namespace Vista.Core.Data;

/// <summary>
/// TR: Yazma isteklerinde dışarıdan gelen ID'lerin gerçekten aktif kiracıya ait olduğunu doğrular.
///     Sorgular global kiracı filtresinden geçtiği için başka mandantın kaydı bulunamaz.
///     Soft-delete durumu burada değerlendirilmez; kontrol yalnızca sahiplik içindir.
/// DE: Prüft bei Schreibzugriffen, ob übergebene IDs zum aktiven Mandanten gehören.
///     Die Abfragen laufen über den globalen Mandantenfilter, fremde Datensätze bleiben unsichtbar.
///     Soft-Delete wird hier nicht bewertet, die Prüfung betrifft nur die Eigentümerschaft.
/// </summary>
public static class MandantOwnershipExtensions
{
    public static Task<bool> KundeGehoertZumMandantenAsync(this AppDbContext db, Guid kundeId)
        => db.Kunden.AnyAsync(k => k.Id == kundeId);

    public static Task<bool> ProjektGehoertZumMandantenAsync(this AppDbContext db, Guid projektId)
        => db.Projekte.AnyAsync(p => p.Id == projektId);

    public static Task<bool> TicketGehoertZumMandantenAsync(this AppDbContext db, Guid ticketId)
        => db.Tickets.AnyAsync(t => t.Id == ticketId);

    public static Task<bool> FilialeGehoertZumMandantenAsync(this AppDbContext db, Guid filialeId)
        => db.Filialen.AnyAsync(f => f.Id == filialeId);

    public static Task<bool> BenutzerGehoertZumMandantenAsync(this AppDbContext db, string benutzerId)
        => db.MandantBenutzer.AnyAsync(u => u.Id == benutzerId);

    /// <summary>
    /// TR: Verilen kullanıcı ID'lerinden yalnızca aktif kiracıya ait olanları döndürür.
    /// DE: Liefert nur die Benutzer-IDs zurück, die zum aktiven Mandanten gehören.
    /// </summary>
    public static Task<List<Benutzer>> BenutzerDesMandantenAsync(this AppDbContext db, IEnumerable<string> benutzerIds)
    {
        var ids = benutzerIds.Distinct().ToList();
        return db.MandantBenutzer.Where(u => ids.Contains(u.Id)).ToListAsync();
    }
}
