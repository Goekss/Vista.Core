using System.Collections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vista.Core.Controllers;
using Vista.Core.Data;
using Vista.Core.DTOs.Ansprechpartner;
using Vista.Core.Models;
using Vista.Tests.Helpers;

namespace Vista.Tests.ControllerTests;

public class AnsprechpartnerControllerTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private AnsprechpartnerController CreateController(AppDbContext db)
    {
        return new AnsprechpartnerController(db, TestDbHelper.CreateLogger<AnsprechpartnerController>(), TestDbHelper.CreateCrmOptions())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = TestDbHelper.CreateHttpContext(_tenantA)
            }
        };
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenKundeBelongsToTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Kunde A" };
        db.Kunden.Add(kunde);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Create(new AnsprechpartnerRequestDto
        {
            KundeId = kunde.Id,
            Name = "Max Muster",
            Email = "max@example.com"
        });

        Assert.IsType<CreatedAtActionResult>(result);
        Assert.Single(db.Ansprechpartner);
    }

    [Fact]
    public async Task Create_ReturnsForbidden_WhenKundeBelongsToOtherTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremderKunde = new Kunde { MandantId = _tenantB, Unternehmen = "Kunde B" };
        db.Kunden.Add(fremderKunde);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Create(new AnsprechpartnerRequestDto
        {
            KundeId = fremderKunde.Id,
            Name = "Eindringling"
        });

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, status.StatusCode);
        Assert.Empty(db.Ansprechpartner);
    }

    [Fact]
    public async Task GetByKunde_ReturnsOnlyAnsprechpartnerOfCurrentTenant()
    {
        var kundeId = Guid.NewGuid();
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Ansprechpartner.Add(new Ansprechpartner { MandantId = _tenantA, KundeId = kundeId, Name = "Eigener" });
        db.Ansprechpartner.Add(new Ansprechpartner { MandantId = _tenantB, KundeId = kundeId, Name = "Fremder" });
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetByKunde(kundeId);

        var ok = Assert.IsType<OkObjectResult>(result);
        var list = ((IEnumerable)ok.Value!).Cast<object>().ToList();
        Assert.Single(list);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_ForUnknownId()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);

        var result = await CreateController(db).Update(Guid.NewGuid(), new AnsprechpartnerRequestDto { Name = "X" });

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Delete_SoftDeletesEntity()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var ap = new Ansprechpartner { MandantId = _tenantA, KundeId = Guid.NewGuid(), Name = "Zu löschen" };
        db.Ansprechpartner.Add(ap);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Delete(ap.Id);

        Assert.IsType<NoContentResult>(result);
        var gespeichert = await db.Ansprechpartner.FirstAsync(x => x.Id == ap.Id);
        Assert.True(gespeichert.IstGeloescht);
    }
}
