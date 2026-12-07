using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Vista.Core.Controllers;
using Vista.Core.Data;
using Vista.Core.DTOs.Filiale;
using Vista.Core.DTOs.Kunde;
using Vista.Core.DTOs.Common;
using Vista.Core.Models;
using Vista.Core.Options;
using Vista.Tests.Helpers;

namespace Vista.Tests.ControllerTests;

public class FilialeControllerTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private FilialeController CreateController(AppDbContext db, IOptions<CrmOptions>? crm = null)
    {
        return new FilialeController(
            db,
            TestDbHelper.CreateLogger<FilialeController>(),
            crm ?? TestDbHelper.CreateCrmOptions())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = TestDbHelper.CreateHttpContext(_tenantA)
            }
        };
    }

    [Fact]
    public async Task GetAll_ReturnsOnlyFilialenOfCurrentTenant_WithKundeName()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Alpha GmbH" };
        db.Kunden.Add(kunde);
        db.Filialen.Add(new Filiale { MandantId = _tenantA, Name = "A-Zentrale", KundeId = kunde.Id });
        db.Filialen.Add(new Filiale { MandantId = _tenantB, Name = "B-Zentrale", KundeId = Guid.NewGuid() });
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetAll(1, 20);

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<FilialeResponseDto>>(ok.Value);
        var item = Assert.Single(paged.Items);
        Assert.Equal("A-Zentrale", item.Name);
        Assert.Equal("Alpha GmbH", item.KundeName);
        Assert.Equal(_tenantA, item.MandantId);
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenKundeBelongsToTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Alpha GmbH" };
        db.Kunden.Add(kunde);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Create(new FilialeRequestDto
        {
            Name = "Alpha Berlin",
            Adresse = "Berlin",
            Telefon = "+49 30 1",
            KundeId = kunde.Id
        });

        Assert.IsType<CreatedAtActionResult>(result);
        var filiale = Assert.Single(db.Filialen.ToList());
        Assert.Equal("Alpha Berlin", filiale.Name);
        Assert.Equal(_tenantA, filiale.MandantId);
    }

    [Fact]
    public async Task Create_ReturnsForbidden_WhenKundeBelongsToOtherTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremd = new Kunde { MandantId = _tenantB, Unternehmen = "Fremd AG" };
        db.Kunden.Add(fremd);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Create(new FilialeRequestDto
        {
            Name = "Übernahme",
            KundeId = fremd.Id
        });

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, status.StatusCode);
        Assert.Empty(db.Filialen);
    }

    [Fact]
    public async Task Delete_BlocksLastFiliale_WhenStrengeStrukturIsActive()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kundeId = Guid.NewGuid();
        var filiale = new Filiale { MandantId = _tenantA, Name = "Einzige", KundeId = kundeId };
        db.Filialen.Add(filiale);
        await db.SaveChangesAsync();

        var result = await CreateController(db, TestDbHelper.CreateCrmOptions(strengeStruktur: true))
            .Delete(filiale.Id);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.NotNull(conflict.Value);
        var gespeichert = await db.Filialen.FindAsync(filiale.Id);
        Assert.False(gespeichert!.IstGeloescht);
    }

    [Fact]
    public async Task Delete_AllowsLastFiliale_WhenStrengeStrukturIsInactive()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var filiale = new Filiale { MandantId = _tenantA, Name = "Einzige", KundeId = Guid.NewGuid() };
        db.Filialen.Add(filiale);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Delete(filiale.Id);

        Assert.IsType<NoContentResult>(result);
        var gespeichert = await db.Filialen.FirstAsync(f => f.Id == filiale.Id);
        Assert.True(gespeichert.IstGeloescht);
    }

    [Fact]
    public async Task Delete_AllowsFiliale_WhenAnotherFilialeRemains()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kundeId = Guid.NewGuid();
        var erste = new Filiale { MandantId = _tenantA, Name = "Erste", KundeId = kundeId };
        var zweite = new Filiale { MandantId = _tenantA, Name = "Zweite", KundeId = kundeId };
        db.Filialen.AddRange(erste, zweite);
        await db.SaveChangesAsync();

        var result = await CreateController(db, TestDbHelper.CreateCrmOptions(strengeStruktur: true))
            .Delete(erste.Id);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task GetByKunde_ReturnsFilialenOfThatKundeOnly()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Ziel AG" };
        var andererKunde = new Kunde { MandantId = _tenantA, Unternehmen = "Andere AG" };
        db.Kunden.AddRange(kunde, andererKunde);
        db.Filialen.Add(new Filiale { MandantId = _tenantA, Name = "Passend", KundeId = kunde.Id });
        db.Filialen.Add(new Filiale { MandantId = _tenantA, Name = "Anderer", KundeId = andererKunde.Id });
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetByKunde(kunde.Id);

        var ok = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<List<FilialeResponseDto>>(ok.Value);
        Assert.Equal("Passend", Assert.Single(list).Name);
    }
}
