using Microsoft.AspNetCore.Mvc;
using Vista.Core.Controllers;
using Vista.Core.Data;
using Vista.Core.DTOs.Zahlung;
using Vista.Core.Enums;
using Vista.Core.Models;
using Vista.Tests.Helpers;

namespace Vista.Tests.ControllerTests;

public class ZahlungControllerTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private ZahlungController CreateController(AppDbContext db)
    {
        return new ZahlungController(db, TestDbHelper.CreateLogger<ZahlungController>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = TestDbHelper.CreateHttpContext(_tenantA)
            }
        };
    }

    [Fact]
    public async Task GetAll_ReturnsOnlyZahlungenOfCurrentTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Zahlungen.Add(new Zahlung { MandantId = _tenantA, Betrag = 10m, ZahlungsDatum = DateTime.UtcNow });
        db.Zahlungen.Add(new Zahlung { MandantId = _tenantB, Betrag = 99m, ZahlungsDatum = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetAll();

        var ok = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<List<ZahlungResponseDto>>(ok.Value);
        var item = Assert.Single(list);
        Assert.Equal(_tenantA, item.MandantId);
        Assert.Equal(10m, item.Betrag);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_ForOtherTenantEntity()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremde = new Zahlung { MandantId = _tenantB, Betrag = 50m, ZahlungsDatum = DateTime.UtcNow };
        db.Zahlungen.Add(fremde);
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetById(fremde.Id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_UsesMandantClaimAndStartsAsAusstehend()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);

        var result = await CreateController(db).Create(new ZahlungRequestDto { Betrag = 250.75m, IBAN = "DE89370400440532013000" });

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var dto = Assert.IsType<ZahlungResponseDto>(created.Value);
        Assert.Equal(_tenantA, dto.MandantId);
        Assert.Equal(250.75m, dto.Betrag);
        Assert.Equal(ZahlungStatus.Ausstehend, dto.Status);
    }

    [Fact]
    public async Task UpdateStatus_ChangesStatus()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var zahlung = new Zahlung { MandantId = _tenantA, Betrag = 20m, ZahlungsDatum = DateTime.UtcNow };
        db.Zahlungen.Add(zahlung);
        await db.SaveChangesAsync();

        var result = await CreateController(db).UpdateStatus(zahlung.Id, ZahlungStatus.Abgeschlossen);

        Assert.IsType<NoContentResult>(result);
        var gespeichert = await db.Zahlungen.FindAsync(zahlung.Id);
        Assert.Equal(ZahlungStatus.Abgeschlossen, gespeichert!.Status);
    }

    [Fact]
    public async Task UpdateStatus_ReturnsNotFound_ForUnknownId()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);

        var result = await CreateController(db).UpdateStatus(Guid.NewGuid(), ZahlungStatus.Abgeschlossen);

        Assert.IsType<NotFoundResult>(result);
    }
}
