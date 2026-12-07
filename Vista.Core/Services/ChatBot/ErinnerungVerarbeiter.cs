using Microsoft.EntityFrameworkCore;
using Vista.Core.Data;

namespace Vista.Core.Services.ChatBot;

/// <summary>
/// TR: Zamanı gelmiş hatırlatmaları işler. Arka plan servisi HttpContext olmadan çalıştığı için
///     kiracı filtresi bilinçli olarak atlanır; her kayıt kendi MandantId'siyle işlenir.
/// DE: Verarbeitet fällige Erinnerungen. Der Hintergrunddienst läuft ohne HttpContext,
///     daher wird der Mandantenfilter bewusst ignoriert; jeder Datensatz behält seine MandantId.
/// </summary>
public class ErinnerungVerarbeiter
{
    private const int MaxProLauf = 100;

    private readonly AppDbContext _db;
    private readonly IEmailService _emailService;
    private readonly ILogger<ErinnerungVerarbeiter> _logger;

    public ErinnerungVerarbeiter(AppDbContext db, IEmailService emailService, ILogger<ErinnerungVerarbeiter> logger)
    {
        _db = db;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<int> VerarbeitenAsync(DateTime jetztUtc, CancellationToken cancellationToken = default)
    {
        var faellige = await _db.Erinnerungen
            .IgnoreQueryFilters()
            .Where(e => !e.IstErledigt && !e.IstGeloescht && e.FaelligAm <= jetztUtc)
            .OrderBy(e => e.FaelligAm)
            .Take(MaxProLauf)
            .ToListAsync(cancellationToken);

        if (faellige.Count == 0)
            return 0;

        var verarbeitet = 0;
        foreach (var erinnerung in faellige)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(erinnerung.EmpfaengerEmail))
                {
                    await _emailService.SendenAsync(
                        erinnerung.EmpfaengerEmail,
                        $"Vista Erinnerung: {erinnerung.Titel}",
                        BaueHtml(erinnerung.Titel, erinnerung.Beschreibung, erinnerung.FaelligAm));
                }

                erinnerung.IstErledigt = true;
                erinnerung.ErledigtAm = jetztUtc;
                erinnerung.Fehler = null;
                verarbeitet++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erinnerung konnte nicht versendet werden | Id: {Id}", erinnerung.Id);
                erinnerung.Fehler = ex.Message;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return verarbeitet;
    }

    private static string BaueHtml(string titel, string beschreibung, DateTime faelligAm) =>
        $"<h3>Erinnerung: {titel}</h3>" +
        $"<p>Fällig: {faelligAm:dd.MM.yyyy HH:mm} (UTC)</p>" +
        (string.IsNullOrWhiteSpace(beschreibung) ? string.Empty : $"<p>{beschreibung}</p>");
}
