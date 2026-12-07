using Vista.Core.Data;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot.Aktionen;

public class TerminErstellenHandler : IVikaAktionsHandler
{
    private readonly AppDbContext _db;

    public TerminErstellenHandler(AppDbContext db) => _db = db;

    public string Typ => VikaAktionTypen.TerminErstellen;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<TerminParameter>(aktion);
        if (string.IsNullOrWhiteSpace(p.Titel))
            throw new InvalidOperationException("Titel fehlt.");
        if (p.StartAm == default)
            throw new InvalidOperationException("Startzeit fehlt.");
        if (p.DauerMinuten <= 0)
            throw new InvalidOperationException("Dauer muss positiv sein.");

        var termin = new Termin
        {
            MandantId = aktion.MandantId,
            Titel = p.Titel.Trim(),
            Beschreibung = p.Beschreibung ?? string.Empty,
            StartAm = p.StartAm,
            DauerMinuten = p.DauerMinuten,
            Ort = p.Ort,
            Teilnehmer = p.Teilnehmer,
            OrganisatorId = aktion.VorgeschlagenVon
        };
        _db.Termine.Add(termin);

        // TR: Toplantıdan 15 dk önce otomatik hatırlatma; arka plan servisi e-posta gönderir.
        // DE: Automatische Erinnerung 15 Minuten vor dem Termin; der Hintergrunddienst sendet die E-Mail.
        var erinnerungsZeit = p.StartAm.AddMinutes(-15);
        if (erinnerungsZeit > DateTime.UtcNow)
        {
            _db.Erinnerungen.Add(new Erinnerung
            {
                MandantId = aktion.MandantId,
                Titel = $"Termin: {termin.Titel}",
                Beschreibung = $"Beginnt um {p.StartAm:dd.MM.yyyy HH:mm}.",
                FaelligAm = erinnerungsZeit,
                BenutzerId = aktion.VorgeschlagenVon
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return $"Termin '{termin.Titel}' am {termin.StartAm:dd.MM.yyyy HH:mm} ({termin.DauerMinuten} Min.) erstellt (ID: {termin.Id}).";
    }
}
