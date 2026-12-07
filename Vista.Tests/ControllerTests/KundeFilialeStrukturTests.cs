using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Vista.Core.Controllers;
using Vista.Core.DTOs.Kunde;
using Vista.Core.Models;
using Vista.Core.Services;
using Vista.Tests.Helpers;

namespace Vista.Tests.ControllerTests;

public class KundeFilialeStrukturTests
{
    private readonly Guid _tenantA = Guid.NewGuid();

    private KundeController CreateController(Vista.Core.Data.AppDbContext db, bool autoDefaultFiliale)
    {
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.ContentRootPath).Returns(Directory.GetCurrentDirectory());
        var fileStorage = new Mock<FileStorageService>(
            MockBehavior.Loose, mockEnv.Object, new Mock<ILogger<FileStorageService>>().Object).Object;

        return new KundeController(
            db,
            TestDbHelper.CreateLogger<KundeController>(),
            fileStorage,
            TestDbHelper.CreateCrmOptions(autoDefaultFiliale: autoDefaultFiliale))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = TestDbHelper.CreateHttpContext(_tenantA)
            }
        };
    }

    [Fact]
    public async Task Create_LegtAutomatischStandardfilialeAn()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);

        var result = await CreateController(db, autoDefaultFiliale: true).Create(new KundeRequestDto
        {
            Unternehmen = "Neue AG",
            Vorname = "Max",
            Nachname = "Muster",
            Email = "max@neue.local",
            Adresse = "Musterstr. 1"
        });

        Assert.IsType<CreatedAtActionResult>(result);
        var kunde = Assert.Single(db.Kunden.ToList());
        var filiale = Assert.Single(db.Filialen.ToList());
        Assert.Equal("Hauptsitz", filiale.Name);
        Assert.Equal(kunde.Id, filiale.KundeId);
        Assert.Equal(_tenantA, filiale.MandantId);
    }

    [Fact]
    public async Task Create_OhneAutoFiliale_LegtKeineFilialeAn()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);

        await CreateController(db, autoDefaultFiliale: false).Create(new KundeRequestDto
        {
            Unternehmen = "Ohne Filiale AG",
            Vorname = "A",
            Nachname = "B",
            Email = "ab@ohne.local"
        });

        Assert.Single(db.Kunden.ToList());
        Assert.Empty(db.Filialen.ToList());
    }
}
