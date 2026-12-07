using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vista.Core.Models;
using Vista.Core.Services;
using Vista.Core.Services.ChatBot;
using Vista.Tests.Helpers;
using Xunit;

namespace Vista.Tests.ChatBot;

public class ErinnerungVerarbeiterTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private sealed class FakeEmail : IEmailService
    {
        public List<(string An, string Betreff, string Inhalt)> Gesendet { get; } = new();
        public bool Wirft { get; set; }

        public Task SendVerificationCodeAsync(string empfaengerEmail, string code) => Task.CompletedTask;
        public Task SendStatusChangeAsync(string empfaengerEmail, string ticketTitel, string alterStatus, string neuerStatus) => Task.CompletedTask;

        public Task SendenAsync(string empfaengerEmail, string betreff, string htmlInhalt)
        {
            if (Wirft)
                throw new InvalidOperationException("SMTP nicht erreichbar");

            Gesendet.Add((empfaengerEmail, betreff, htmlInhalt));
            return Task.CompletedTask;
        }
    }

    private static ErinnerungVerarbeiter CreateVerarbeiter(Vista.Core.Data.AppDbContext db, IEmailService email)
        => new(db, email, NullLogger<ErinnerungVerarbeiter>.Instance);

    private static Erinnerung NeueErinnerung(Guid mandantId, DateTime faelligAm, string? email = "kunde@example.com") => new()
    {
        MandantId = mandantId,
        Titel = "Angebot nachfassen",
        Beschreibung = "Kunde anrufen",
        FaelligAm = faelligAm,
        EmpfaengerEmail = email
    };

    [Fact]
    public async Task FaelligeErinnerung_WirdVersendetUndErledigt()
    {
        var dbName = $"ErinnerungDb_{Guid.NewGuid()}";
        using (var seed = TestDbHelper.CreateContext(null, dbName))
        {
            seed.Erinnerungen.Add(NeueErinnerung(_tenantA, DateTime.UtcNow.AddMinutes(-5)));
            await seed.SaveChangesAsync();
        }

        using var db = TestDbHelper.CreateContext(null, dbName);
        var email = new FakeEmail();
        var verarbeiter = CreateVerarbeiter(db, email);

        var anzahl = await verarbeiter.VerarbeitenAsync(DateTime.UtcNow);

        Assert.Equal(1, anzahl);
        Assert.Single(email.Gesendet);
        Assert.Contains("Angebot nachfassen", email.Gesendet[0].Betreff);

        var erinnerung = db.Erinnerungen.IgnoreQueryFilters().Single();
        Assert.True(erinnerung.IstErledigt);
        Assert.NotNull(erinnerung.ErledigtAm);
    }

    [Fact]
    public async Task ZukuenftigeErinnerung_WirdNichtVerarbeitet()
    {
        var dbName = $"ErinnerungDb_{Guid.NewGuid()}";
        using (var seed = TestDbHelper.CreateContext(null, dbName))
        {
            seed.Erinnerungen.Add(NeueErinnerung(_tenantA, DateTime.UtcNow.AddHours(2)));
            await seed.SaveChangesAsync();
        }

        using var db = TestDbHelper.CreateContext(null, dbName);
        var email = new FakeEmail();

        var anzahl = await CreateVerarbeiter(db, email).VerarbeitenAsync(DateTime.UtcNow);

        Assert.Equal(0, anzahl);
        Assert.Empty(email.Gesendet);
        Assert.False(db.Erinnerungen.IgnoreQueryFilters().Single().IstErledigt);
    }

    [Fact]
    public async Task ErinnerungOhneEmail_WirdOhneVersandErledigt()
    {
        using var db = TestDbHelper.CreateContext(null);
        db.Erinnerungen.Add(NeueErinnerung(_tenantA, DateTime.UtcNow.AddMinutes(-1), email: null));
        await db.SaveChangesAsync();

        var email = new FakeEmail();
        var anzahl = await CreateVerarbeiter(db, email).VerarbeitenAsync(DateTime.UtcNow);

        Assert.Equal(1, anzahl);
        Assert.Empty(email.Gesendet);
        Assert.True(db.Erinnerungen.IgnoreQueryFilters().Single().IstErledigt);
    }

    [Fact]
    public async Task Fehlversand_SetztFehlerUndBleibtOffen()
    {
        using var db = TestDbHelper.CreateContext(null);
        db.Erinnerungen.Add(NeueErinnerung(_tenantA, DateTime.UtcNow.AddMinutes(-1)));
        await db.SaveChangesAsync();

        var email = new FakeEmail { Wirft = true };
        var anzahl = await CreateVerarbeiter(db, email).VerarbeitenAsync(DateTime.UtcNow);

        Assert.Equal(0, anzahl);
        var erinnerung = db.Erinnerungen.IgnoreQueryFilters().Single();
        Assert.False(erinnerung.IstErledigt);
        Assert.Contains("SMTP nicht erreichbar", erinnerung.Fehler);
    }

    [Fact]
    public async Task MehrereMandanten_WerdenBeideVerarbeitet()
    {
        using var db = TestDbHelper.CreateContext(null);
        db.Erinnerungen.AddRange(
            NeueErinnerung(_tenantA, DateTime.UtcNow.AddMinutes(-1), "a@example.com"),
            NeueErinnerung(_tenantB, DateTime.UtcNow.AddMinutes(-1), "b@example.com"));
        await db.SaveChangesAsync();

        var email = new FakeEmail();
        var anzahl = await CreateVerarbeiter(db, email).VerarbeitenAsync(DateTime.UtcNow);

        Assert.Equal(2, anzahl);
        Assert.Equal(2, email.Gesendet.Count);
        Assert.All(db.Erinnerungen.IgnoreQueryFilters().ToList(), e => Assert.True(e.IstErledigt));
    }

    [Fact]
    public async Task ZweiterLauf_VersendetNichtErneut()
    {
        using var db = TestDbHelper.CreateContext(null);
        db.Erinnerungen.Add(NeueErinnerung(_tenantA, DateTime.UtcNow.AddMinutes(-1)));
        await db.SaveChangesAsync();

        var email = new FakeEmail();
        var verarbeiter = CreateVerarbeiter(db, email);

        await verarbeiter.VerarbeitenAsync(DateTime.UtcNow);
        var zweiterLauf = await verarbeiter.VerarbeitenAsync(DateTime.UtcNow);

        Assert.Equal(0, zweiterLauf);
        Assert.Single(email.Gesendet);
    }
}
