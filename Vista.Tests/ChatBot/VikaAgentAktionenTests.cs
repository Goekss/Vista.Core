using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;
using Moq;
using Vista.Core.Data;
using Vista.Core.Enums;
using Vista.Core.Models;
using Vista.Core.Plugins;
using Vista.Core.Services;
using Vista.Core.Services.ChatBot;
using Vista.Core.Services.ChatBot.Aktionen;
using Vista.Tests.Helpers;
using Xunit;

namespace Vista.Tests.ChatBot;

public class VikaAgentAktionenTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private sealed class FakeEmail : IEmailService
    {
        public List<(string An, string Betreff, string Inhalt)> Gesendet { get; } = new();

        public Task SendVerificationCodeAsync(string empfaengerEmail, string code) => Task.CompletedTask;
        public Task SendStatusChangeAsync(string empfaengerEmail, string ticketTitel, string alterStatus, string neuerStatus) => Task.CompletedTask;

        public Task SendenAsync(string empfaengerEmail, string betreff, string htmlInhalt)
        {
            Gesendet.Add((empfaengerEmail, betreff, htmlInhalt));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSms : ISmsService
    {
        public List<(string Telefon, string Text)> Gesendet { get; } = new();

        public Task SendenAsync(string telefon, string text, CancellationToken cancellationToken = default)
        {
            Gesendet.Add((telefon, text));
            return Task.CompletedTask;
        }
    }

    private static IWebHostEnvironment FakeEnv(string contentRoot)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.ContentRootPath).Returns(contentRoot);
        return env.Object;
    }

    private static VikaAktionsService CreateService(
        AppDbContext db,
        IEmailService email,
        ISmsService sms,
        IWebHostEnvironment? env = null)
    {
        var handlers = new IVikaAktionsHandler[]
        {
            new KanbanBoardErstellenHandler(db),
            new KanbanAufgabeErstellenHandler(db),
            new BerichtErstellenHandler(db, env ?? FakeEnv(Directory.GetCurrentDirectory())),
            new MailSendenHandler(email),
            new SmsSendenHandler(sms),
            new ErinnerungErstellenHandler(db),
            new TerminErstellenHandler(db)
        };

        return new VikaAktionsService(db, new VikaAktionsRegistry(handlers), NullLogger<VikaAktionsService>.Instance);
    }

    [Fact]
    public async Task KanbanBoard_ErstNachFreigabe_Angelegt()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Alpha AG", Vorname = "A", Nachname = "B", Email = "a@alpha.local" };
        db.Kunden.Add(kunde);
        await db.SaveChangesAsync();

        var service = CreateService(db, new FakeEmail(), new FakeSms());

        var dto = await service.VorschlagenAsync(
            VikaAktionTypen.KanbanBoardErstellen,
            "Kanban-Board 'Alpha' erstellen",
            new KanbanBoardParameter("Alpha", "Testboard", new List<string> { "Analyse", "Umsetzung" }, kunde.Id),
            _tenantA,
            "user-a");

        Assert.Empty(db.Projekte);

        var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-a");

        Assert.NotNull(ergebnis);
        Assert.True(ergebnis!.Erfolgreich);

        var projekt = Assert.Single(db.Projekte.ToList());
        Assert.Equal("Alpha", projekt.Name);
        Assert.Equal(_tenantA, projekt.MandantId);
        Assert.Equal(kunde.Id, projekt.KundeId);

        var aufgaben = db.KanbanAufgaben.ToList();
        Assert.Equal(2, aufgaben.Count);
        Assert.All(aufgaben, a => Assert.Equal(KanbanSpalten.Backlog, a.Spalte));
    }

    [Fact]
    public async Task KanbanAufgabe_FremdesProjekt_SchlaegtFehl()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremdesProjekt = new Projekt { MandantId = _tenantB, Name = "B Projekt" };
        db.Projekte.Add(fremdesProjekt);
        await db.SaveChangesAsync();

        var service = CreateService(db, new FakeEmail(), new FakeSms());
        var dto = await service.VorschlagenAsync(
            VikaAktionTypen.KanbanAufgabeErstellen,
            "Aufgabe erstellen",
            new KanbanAufgabeParameter(fremdesProjekt.Id, "Test", null, null, null, null),
            _tenantA,
            "user-a");

        var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-a");

        Assert.NotNull(ergebnis);
        Assert.False(ergebnis!.Erfolgreich);
        Assert.Equal(VikaAktionStatus.Fehlgeschlagen.ToString(), ergebnis.Status);
        Assert.Empty(db.KanbanAufgaben);
    }

    [Fact]
    public async Task Bericht_SchreibtMarkdownDatei()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"vista-bericht-{Guid.NewGuid()}");
        try
        {
            using var db = TestDbHelper.CreateContext(_tenantA);
            var service = CreateService(db, new FakeEmail(), new FakeSms(), FakeEnv(tempRoot));

            var dto = await service.VorschlagenAsync(
                VikaAktionTypen.BerichtErstellen,
                "Bericht erstellen",
                new BerichtParameter("Wochenbericht", "# Inhalt", "v2"),
                _tenantA,
                "user-a");

            var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-a");

            Assert.NotNull(ergebnis);
            Assert.True(ergebnis!.Erfolgreich);

            var bericht = Assert.Single(db.Berichte.ToList());
            Assert.Equal("Wochenbericht", bericht.Titel);
            Assert.Equal("v2", bericht.Version);
            Assert.True(File.Exists(bericht.DateiPfad));
            Assert.Equal("# Inhalt", await File.ReadAllTextAsync(bericht.DateiPfad));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public async Task Mail_Senden_NutztEmailService_UndPrueftAdresse()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var email = new FakeEmail();
        var service = CreateService(db, email, new FakeSms());

        var gueltig = await service.VorschlagenAsync(
            VikaAktionTypen.MailSenden, "E-Mail senden",
            new MailParameter("kunde@example.com", "Status", "<p>Hallo</p>"), _tenantA, "user-a");

        var ok = await service.BestaetigenAsync(gueltig.Id, "admin-a");
        Assert.True(ok!.Erfolgreich);
        Assert.Single(email.Gesendet);
        Assert.Equal("kunde@example.com", email.Gesendet[0].An);

        var ungueltig = await service.VorschlagenAsync(
            VikaAktionTypen.MailSenden, "E-Mail senden",
            new MailParameter("keine-email", "Status", "x"), _tenantA, "user-a");

        var fehler = await service.BestaetigenAsync(ungueltig.Id, "admin-a");
        Assert.False(fehler!.Erfolgreich);
        Assert.Single(email.Gesendet);
    }

    [Fact]
    public async Task Sms_Senden_NutztSmsService()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var sms = new FakeSms();
        var service = CreateService(db, new FakeEmail(), sms);

        var dto = await service.VorschlagenAsync(
            VikaAktionTypen.SmsSenden, "SMS senden",
            new SmsParameter("+491701234567", "Termin in 15 Minuten"), _tenantA, "user-a");

        var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-a");

        Assert.True(ergebnis!.Erfolgreich);
        Assert.Single(sms.Gesendet);
        Assert.Equal("+491701234567", sms.Gesendet[0].Telefon);
    }

    [Fact]
    public async Task Termin_ErzeugtAutomatischeErinnerung()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var service = CreateService(db, new FakeEmail(), new FakeSms());
        var start = DateTime.UtcNow.AddDays(2);

        var dto = await service.VorschlagenAsync(
            VikaAktionTypen.TerminErstellen, "Termin erstellen",
            new TerminParameter("Kundentermin", start, 45, "kunde@example.com", "Berlin", null),
            _tenantA, "user-a");

        var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-a");

        Assert.True(ergebnis!.Erfolgreich);

        var termin = Assert.Single(db.Termine.ToList());
        Assert.Equal(45, termin.DauerMinuten);

        var erinnerung = Assert.Single(db.Erinnerungen.ToList());
        Assert.Equal(start.AddMinutes(-15), erinnerung.FaelligAm);
        Assert.Equal(_tenantA, erinnerung.MandantId);
    }

    [Fact]
    public async Task Erinnerung_Erstellen_PersistiertFaelligkeit()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var service = CreateService(db, new FakeEmail(), new FakeSms());
        var faellig = DateTime.UtcNow.AddDays(1);

        var dto = await service.VorschlagenAsync(
            VikaAktionTypen.ErinnerungErstellen, "Erinnerung erstellen",
            new ErinnerungParameter("Angebot nachfassen", faellig, "Kunde anrufen", "kunde@example.com"),
            _tenantA, "user-a");

        var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-a");

        Assert.True(ergebnis!.Erfolgreich);
        var erinnerung = Assert.Single(db.Erinnerungen.ToList());
        Assert.Equal("Angebot nachfassen", erinnerung.Titel);
        Assert.Equal("kunde@example.com", erinnerung.EmpfaengerEmail);
        Assert.False(erinnerung.IstErledigt);
    }

    [Fact]
    public async Task Plugin_Vorschlag_FuehrtNichtsAus()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "user-a") }, "TestAuth"))
        };
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.SetupGet(a => a.HttpContext).Returns(httpContext);

        var kontext = new VikaKontext(db, accessor.Object);
        var service = CreateService(db, new FakeEmail(), new FakeSms());
        var plugin = new KanbanPlugin(service, db, kontext);

        db.Kunden.Add(new Kunde { MandantId = _tenantA, Unternehmen = "Beta AG", Vorname = "B", Nachname = "A", Email = "b@beta.local" });
        await db.SaveChangesAsync();

        var antwort = await plugin.BoardErstellen("Beta Board", "Beta");

        Assert.Contains("Freigabe erforderlich", antwort);
        Assert.Empty(db.Projekte);
        Assert.Single(db.VikaAktionen.ToList());
    }

    [Fact]
    public void PluginSammlung_RegistriertAllePlugins()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kontext = new VikaKontext(db, new Mock<IHttpContextAccessor>().Object);
        var service = CreateService(db, new FakeEmail(), new FakeSms());

        var sammlung = new VikaPluginSammlung(
            new KanbanPlugin(service, db, kontext),
            new BerichtPlugin(service, db, kontext),
            new BenachrichtigungPlugin(service, kontext),
            new ErinnerungPlugin(service, db, kontext),
            new TerminPlugin(service, db, kontext));

        var kernel = Kernel.CreateBuilder().Build();
        sammlung.AlleAnKernel(kernel);

        Assert.Equal(5, kernel.Plugins.Count);
        Assert.Contains(kernel.Plugins, p => p.Name == "Kanban");
        Assert.Contains(kernel.Plugins, p => p.Name == "Termin");
    }
}
