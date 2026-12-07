using Microsoft.Extensions.Logging.Abstractions;
using Vista.Core.Data;
using Vista.Core.Enums;
using Vista.Core.Models;
using Vista.Core.Services.ChatBot;
using Vista.Tests.Helpers;
using Xunit;

namespace Vista.Tests.ChatBot;

public class VikaAktionsServiceTests
{
    private const string Typ = "test_aktion";
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private sealed class FakeHandler : IVikaAktionsHandler
    {
        public string Typ => VikaAktionsServiceTests.Typ;
        public int Aufrufe { get; private set; }
        public bool Wirft { get; set; }

        public Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            if (Wirft)
                throw new InvalidOperationException("Ausführung fehlgeschlagen");

            return Task.FromResult("Aktion ausgeführt.");
        }
    }

    private static VikaAktionsService CreateService(AppDbContext db, FakeHandler handler) => new(
        db,
        new VikaAktionsRegistry(new IVikaAktionsHandler[] { handler }),
        NullLogger<VikaAktionsService>.Instance);

    [Fact]
    public async Task Vorschlagen_ErzeugtOffeneAktion_OhneAusfuehrung()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var handler = new FakeHandler();
        var service = CreateService(db, handler);

        var dto = await service.VorschlagenAsync(Typ, "Test Aktion", new { wert = 42 }, _tenantA, "user-1");

        Assert.Equal(VikaAktionStatus.Offen.ToString(), dto.Status);
        Assert.Equal(0, handler.Aufrufe);

        var offene = await service.ListeAsync(VikaAktionStatus.Offen);
        Assert.Single(offene);
    }

    [Fact]
    public async Task Vorschlagen_UnbekannterTyp_Wirft()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var service = CreateService(db, new FakeHandler());

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.VorschlagenAsync("gibt_es_nicht", "x", new { }, _tenantA, "user-1"));
    }

    [Fact]
    public async Task Bestaetigen_FuehrtHandlerGenauEinmalAus()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var handler = new FakeHandler();
        var service = CreateService(db, handler);
        var dto = await service.VorschlagenAsync(Typ, "Test", new { }, _tenantA, "user-1");

        var erstes = await service.BestaetigenAsync(dto.Id, "admin-1");
        Assert.NotNull(erstes);
        Assert.True(erstes!.Erfolgreich);
        Assert.Equal(VikaAktionStatus.Ausgefuehrt.ToString(), erstes.Status);
        Assert.Equal(1, handler.Aufrufe);

        var zweites = await service.BestaetigenAsync(dto.Id, "admin-1");
        Assert.NotNull(zweites);
        Assert.False(zweites!.Erfolgreich);
        Assert.Equal(1, handler.Aufrufe);

        var aktion = await service.FindeAsync(dto.Id);
        Assert.Equal("admin-1", aktion!.EntschiedenVon);
        Assert.NotNull(aktion.AusgefuehrtAm);
    }

    [Fact]
    public async Task Bestaetigen_FehlschlagenderHandler_SetztFehlgeschlagen()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var handler = new FakeHandler { Wirft = true };
        var service = CreateService(db, handler);
        var dto = await service.VorschlagenAsync(Typ, "Test", new { }, _tenantA, "user-1");

        var ergebnis = await service.BestaetigenAsync(dto.Id, "admin-1");

        Assert.NotNull(ergebnis);
        Assert.False(ergebnis!.Erfolgreich);
        Assert.Equal(VikaAktionStatus.Fehlgeschlagen.ToString(), ergebnis.Status);

        var aktion = await service.FindeAsync(dto.Id);
        Assert.Contains("Ausführung fehlgeschlagen", aktion!.Fehler);
    }

    [Fact]
    public async Task Ablehnen_SetztAbgelehnt_OhneAusfuehrung()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var handler = new FakeHandler();
        var service = CreateService(db, handler);
        var dto = await service.VorschlagenAsync(Typ, "Test", new { }, _tenantA, "user-1");

        var ergebnis = await service.AblehnenAsync(dto.Id, "admin-1");

        Assert.NotNull(ergebnis);
        Assert.Equal(VikaAktionStatus.Abgelehnt.ToString(), ergebnis!.Status);
        Assert.Equal(0, handler.Aufrufe);
    }

    [Fact]
    public async Task Bestaetigen_FremdeMandantenAktion_NichtGefunden()
    {
        using var dbB = TestDbHelper.CreateContext(_tenantB);
        var serviceB = CreateService(dbB, new FakeHandler());
        var dto = await serviceB.VorschlagenAsync(Typ, "B Aktion", new { }, _tenantB, "user-b");

        using var dbA = TestDbHelper.CreateContext(_tenantA);
        var serviceA = CreateService(dbA, new FakeHandler());
        var ergebnis = await serviceA.BestaetigenAsync(dto.Id, "admin-a");

        Assert.Null(ergebnis);
    }

    [Fact]
    public async Task Vorschlagen_SerialisiertParameterAlsJson()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var service = CreateService(db, new FakeHandler());

        var dto = await service.VorschlagenAsync(
            Typ, "Kanban", new { projektName = "Alpha", spalten = 3 }, _tenantA, "user-1");

        var aktion = await service.FindeAsync(dto.Id);
        Assert.Contains("projektName", aktion!.ParameterJson);
        Assert.Contains("Alpha", aktion.ParameterJson);
    }
}
