using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vista.Core.Data;
using Vista.Core.DTOs.ChatBot;
using Vista.Core.Enums;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot;

/// <summary>
/// TR: Onaylanan yazma işlemini gerçekten uygulayan sınıflar bu arayüzü uygular.
/// DE: Klassen, die eine freigegebene Schreibaktion ausführen, implementieren dieses Interface.
/// </summary>
public interface IVikaAktionsHandler
{
    string Typ { get; }
    Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default);
}

public class VikaAktionsRegistry
{
    private readonly Dictionary<string, IVikaAktionsHandler> _handlers;

    public VikaAktionsRegistry(IEnumerable<IVikaAktionsHandler> handlers)
    {
        _handlers = handlers.ToDictionary(h => h.Typ, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<string> Typen => _handlers.Keys;

    public bool TryGet(string typ, out IVikaAktionsHandler handler)
        => _handlers.TryGetValue(typ, out handler!);
}

/// <summary>
/// TR: ViKa yazma işlemlerini doğrudan yapmaz; önce "onay bekleyen" aksiyon oluşturur.
///     Kullanıcı onaylayınca ilgili handler çalışır. Böylece mail/toplantı gibi işlemler
///     insan kontrolünden geçer ve ikinci onay aynı işlemi tekrar çalıştırmaz.
/// DE: ViKa führt Schreibaktionen nicht direkt aus, sondern legt eine freigabepflichtige
///     Aktion an. Erst die Freigabe startet den Handler; eine zweite Freigabe führt
///     dieselbe Aktion nicht erneut aus.
/// </summary>
public class VikaAktionsService
{
    private static readonly JsonSerializerOptions JsonOptionen = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly AppDbContext _db;
    private readonly VikaAktionsRegistry _registry;
    private readonly ILogger<VikaAktionsService> _logger;

    public VikaAktionsService(AppDbContext db, VikaAktionsRegistry registry, ILogger<VikaAktionsService> logger)
    {
        _db = db;
        _registry = registry;
        _logger = logger;
    }

    public async Task<VikaAktionDto> VorschlagenAsync(
        string typ,
        string beschreibung,
        object parameter,
        Guid mandantId,
        string? benutzerId,
        CancellationToken cancellationToken = default)
    {
        if (!_registry.TryGet(typ, out _))
            throw new ArgumentException($"Unbekannter Aktionstyp: {typ}", nameof(typ));

        var aktion = new VikaAktion
        {
            MandantId = mandantId,
            Typ = typ,
            Beschreibung = beschreibung,
            ParameterJson = JsonSerializer.Serialize(parameter, JsonOptionen),
            VorgeschlagenVon = benutzerId
        };

        _db.VikaAktionen.Add(aktion);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("VIKA Aktion vorgeschlagen | Id: {Id} | Typ: {Typ}", aktion.Id, typ);
        return ZuDto(aktion);
    }

    public async Task<List<VikaAktionDto>> ListeAsync(VikaAktionStatus? status, CancellationToken cancellationToken = default)
    {
        var query = _db.VikaAktionen.AsNoTracking();
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        var aktionen = await query
            .OrderByDescending(a => a.VorgeschlagenAm)
            .ToListAsync(cancellationToken);

        return aktionen.Select(ZuDto).ToList();
    }

    public Task<VikaAktion?> FindeAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.VikaAktionen.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<VikaAktionErgebnisDto?> BestaetigenAsync(
        Guid id,
        string? benutzerId,
        CancellationToken cancellationToken = default)
    {
        var aktion = await FindeAsync(id, cancellationToken);
        if (aktion is null)
            return null;

        if (aktion.Status != VikaAktionStatus.Offen)
            return NichtAusfuehrbar(aktion);

        aktion.Status = VikaAktionStatus.Bestaetigt;
        aktion.EntschiedenVon = benutzerId;
        aktion.EntschiedenAm = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        if (!_registry.TryGet(aktion.Typ, out var handler))
        {
            aktion.Status = VikaAktionStatus.Fehlgeschlagen;
            aktion.Fehler = $"Kein Handler für Aktionstyp '{aktion.Typ}' registriert.";
            await _db.SaveChangesAsync(cancellationToken);
            return Ergebnis(aktion, false);
        }

        try
        {
            aktion.Ergebnis = await handler.AusfuehrenAsync(aktion, cancellationToken);
            aktion.Status = VikaAktionStatus.Ausgefuehrt;
            aktion.AusgefuehrtAm = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("VIKA Aktion ausgeführt | Id: {Id} | Typ: {Typ}", aktion.Id, aktion.Typ);
            return Ergebnis(aktion, true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "VIKA Aktion fehlgeschlagen | Id: {Id} | Typ: {Typ}", aktion.Id, aktion.Typ);

            // TR: Handler yarıda kaldıysa ChangeTracker'da kaydedilemeyen varlıklar kalır; temizleyip
            //     aksiyonu yeniden yükleyerek hata durumunu kalıcı yazıyoruz (aksi halde 500 döner).
            // DE: Nach einem Fehler bleiben nicht speicherbare Entities im ChangeTracker; wir leeren ihn,
            //     laden die Aktion neu und persistieren den Fehlerstatus (sonst 500).
            _db.ChangeTracker.Clear();

            var erneut = await FindeAsync(id, cancellationToken);
            if (erneut is null)
                return null;

            erneut.Status = VikaAktionStatus.Fehlgeschlagen;
            erneut.Fehler = ex.Message;
            await _db.SaveChangesAsync(cancellationToken);
            return Ergebnis(erneut, false);
        }
    }

    public async Task<VikaAktionErgebnisDto?> AblehnenAsync(
        Guid id,
        string? benutzerId,
        CancellationToken cancellationToken = default)
    {
        var aktion = await FindeAsync(id, cancellationToken);
        if (aktion is null)
            return null;

        if (aktion.Status != VikaAktionStatus.Offen)
            return NichtAusfuehrbar(aktion);

        aktion.Status = VikaAktionStatus.Abgelehnt;
        aktion.EntschiedenVon = benutzerId;
        aktion.EntschiedenAm = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("VIKA Aktion abgelehnt | Id: {Id} | Typ: {Typ}", aktion.Id, aktion.Typ);
        return Ergebnis(aktion, false, "Aktion wurde abgelehnt.");
    }

    private static VikaAktionErgebnisDto NichtAusfuehrbar(VikaAktion aktion) => new()
    {
        Id = aktion.Id,
        Status = aktion.Status.ToString(),
        Erfolgreich = false,
        Nachricht = aktion.Status == VikaAktionStatus.Ausgefuehrt
            ? "Aktion wurde bereits ausgeführt."
            : $"Aktion kann im Status '{aktion.Status}' nicht bearbeitet werden."
    };

    private static VikaAktionErgebnisDto Ergebnis(VikaAktion aktion, bool erfolgreich, string? nachricht = null) => new()
    {
        Id = aktion.Id,
        Status = aktion.Status.ToString(),
        Erfolgreich = erfolgreich,
        Nachricht = nachricht ?? aktion.Ergebnis ?? aktion.Fehler ?? string.Empty
    };

    private static VikaAktionDto ZuDto(VikaAktion aktion) => new()
    {
        Id = aktion.Id,
        Typ = aktion.Typ,
        Beschreibung = aktion.Beschreibung,
        Status = aktion.Status.ToString(),
        VorgeschlagenVon = aktion.VorgeschlagenVon,
        VorgeschlagenAm = aktion.VorgeschlagenAm,
        EntschiedenAm = aktion.EntschiedenAm,
        AusgefuehrtAm = aktion.AusgefuehrtAm,
        Ergebnis = aktion.Ergebnis,
        Fehler = aktion.Fehler
    };
}
