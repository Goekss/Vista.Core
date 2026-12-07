using Vista.Core.Data;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot.Aktionen;

public class ErinnerungErstellenHandler : IVikaAktionsHandler
{
    private readonly AppDbContext _db;

    public ErinnerungErstellenHandler(AppDbContext db) => _db = db;

    public string Typ => VikaAktionTypen.ErinnerungErstellen;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<ErinnerungParameter>(aktion);
        if (string.IsNullOrWhiteSpace(p.Titel))
            throw new InvalidOperationException("Titel fehlt.");
        if (p.FaelligAm == default)
            throw new InvalidOperationException("Fälligkeitszeitpunkt fehlt.");

        var erinnerung = new Erinnerung
        {
            MandantId = aktion.MandantId,
            Titel = p.Titel.Trim(),
            Beschreibung = p.Beschreibung ?? string.Empty,
            FaelligAm = p.FaelligAm,
            EmpfaengerEmail = p.EmpfaengerEmail,
            BenutzerId = aktion.VorgeschlagenVon
        };

        _db.Erinnerungen.Add(erinnerung);
        await _db.SaveChangesAsync(cancellationToken);
        return $"Erinnerung '{erinnerung.Titel}' für {erinnerung.FaelligAm:dd.MM.yyyy HH:mm} erstellt (ID: {erinnerung.Id}).";
    }
}
