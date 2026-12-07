using Microsoft.AspNetCore.Mvc;
using Vista.Core.Controllers;
using Vista.Core.Data;
using Vista.Core.Models;
using Vista.Tests.Helpers;

namespace Vista.Tests.ControllerTests;

public class DashboardControllerTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private static DashboardController CreateController(AppDbContext db) => new(db);

    [Fact]
    public async Task GetStatistics_CountsOnlyCurrentTenantAndActiveRecords()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Kunden.Add(new Kunde { MandantId = _tenantA, Unternehmen = "A1" });
        db.Kunden.Add(new Kunde { MandantId = _tenantA, Unternehmen = "A2" });
        db.Kunden.Add(new Kunde { MandantId = _tenantA, Unternehmen = "Gelöscht", IstGeloescht = true });
        db.Kunden.Add(new Kunde { MandantId = _tenantB, Unternehmen = "Fremd" });

        var kundeId = Guid.NewGuid();
        db.Projekte.Add(new Projekt { MandantId = _tenantA, KundeId = kundeId, Name = "P1", Status = "Laufend" });
        db.Tickets.Add(new Ticket { MandantId = _tenantA, KundeId = kundeId, Titel = "T1", Status = "Offen", Prioritaet = "Hoch" });
        db.Tickets.Add(new Ticket { MandantId = _tenantA, KundeId = kundeId, Titel = "T2", Status = "Geschlossen", Prioritaet = "Niedrig" });
        db.Tickets.Add(new Ticket { MandantId = _tenantB, KundeId = kundeId, Titel = "Fremd", Status = "Offen", Prioritaet = "Hoch" });
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetStatistics();

        var ok = Assert.IsType<OkObjectResult>(result);
        var stats = ok.Value!;
        Assert.Equal(2, GetProperty<int>(stats, "KundenAnzahl"));
        Assert.Equal(1, GetProperty<int>(stats, "ProjekteAnzahl"));
        Assert.Equal(1, GetProperty<int>(stats, "TicketsOffen"));
        Assert.Equal(2, GetProperty<int>(stats, "TicketsGesamt"));
    }

    private static T GetProperty<T>(object source, string name) =>
        (T)source.GetType().GetProperty(name)!.GetValue(source)!;
}
