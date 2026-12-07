using Vista.Core.Data;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot.Aktionen;

public class BerichtErstellenHandler : IVikaAktionsHandler
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public BerichtErstellenHandler(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public string Typ => VikaAktionTypen.BerichtErstellen;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<BerichtParameter>(aktion);
        if (string.IsNullOrWhiteSpace(p.Titel))
            throw new InvalidOperationException("Titel fehlt.");
        if (string.IsNullOrWhiteSpace(p.Inhalt))
            throw new InvalidOperationException("Berichtsinhalt fehlt.");

        var bericht = new Bericht
        {
            MandantId = aktion.MandantId,
            Titel = p.Titel.Trim(),
            Version = string.IsNullOrWhiteSpace(p.Version) ? "v1" : p.Version,
            DateiTyp = "text/markdown"
        };

        var ordner = Path.Combine(_env.ContentRootPath, "Storage", "berichte", bericht.Id.ToString());
        Directory.CreateDirectory(ordner);
        var pfad = Path.Combine(ordner, "bericht.md");

        await File.WriteAllTextAsync(pfad, p.Inhalt, cancellationToken);
        bericht.DateiPfad = pfad;

        _db.Berichte.Add(bericht);
        await _db.SaveChangesAsync(cancellationToken);

        return $"Bericht '{bericht.Titel}' ({bericht.Version}) erstellt (ID: {bericht.Id}).";
    }
}
