using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Vista.Core.Controllers;
using Vista.Core.Data;
using Vista.Core.DTOs.Ansprechpartner;
using Vista.Core.DTOs.Projekt;
using Vista.Core.DTOs.Ticket;
using Vista.Core.Hubs;
using Vista.Core.Models;
using Vista.Core.Services;
using Vista.Tests.Helpers;
using Xunit;

namespace Vista.Tests.SecurityTests;

/// <summary>
/// TR: Yazma endpoint'lerinde dışarıdan gelen ID'lerin sahiplik doğrulamasını test eder.
/// DE: Testet die Eigentumsprüfung übergebener IDs in Schreib-Endpunkten.
/// </summary>
public class MandantOwnershipTests
{
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private const string UserA = "user-a";
    private const string UserA2 = "user-a2";
    private const string UserB = "user-b";

    private static Benutzer NeuerBenutzer(string id, Guid mandantId) => new()
    {
        Id = id,
        UserName = $"{id}@test.local",
        Email = $"{id}@test.local",
        MandantId = mandantId.ToString()
    };

    private static ControllerContext Kontext(Guid mandantId, string userId)
    {
        var claims = new[]
        {
            new Claim("MandantId", mandantId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId)
        };
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
        };
        return new ControllerContext { HttpContext = httpContext };
    }

    private static FileStorageService FakeFileStorage()
    {
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.ContentRootPath).Returns(Directory.GetCurrentDirectory());
        return new Mock<FileStorageService>(
            MockBehavior.Loose, env.Object, new Mock<ILogger<FileStorageService>>().Object).Object;
    }

    private TicketController TicketController(AppDbContext db) => new(
        db,
        new Mock<EmailService>(null!, null!).Object,
        new Mock<IHubContext<BenachrichtigungHub>>().Object,
        TestDbHelper.CreateLogger<TicketController>())
    {
        ControllerContext = Kontext(_tenantA, UserA)
    };

    [Fact]
    public async Task MandantBenutzer_ReturnsOnlyOwnTenantUsers()
    {
        var dbName = $"OwnershipDb_{Guid.NewGuid()}";
        using (var seed = TestDbHelper.CreateContext(null, dbName))
        {
            seed.Users.AddRange(NeuerBenutzer(UserA, _tenantA), NeuerBenutzer(UserB, _tenantB));
            await seed.SaveChangesAsync();
        }

        using var tenantDb = TestDbHelper.CreateContext(_tenantA, dbName);
        var sichtbar = await tenantDb.MandantBenutzer.ToListAsync();
        Assert.Single(sichtbar);
        Assert.Equal(UserA, sichtbar[0].Id);

        using var anonym = TestDbHelper.CreateContext(null, dbName);
        Assert.Empty(await anonym.MandantBenutzer.ToListAsync());
    }

    [Fact]
    public async Task Projekt_AssignBenutzer_RejectsForeignTenantUser()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Users.AddRange(NeuerBenutzer(UserA, _tenantA), NeuerBenutzer(UserB, _tenantB));
        var projekt = new Projekt { MandantId = _tenantA, Name = "P", KundeId = Guid.NewGuid() };
        db.Projekte.Add(projekt);
        await db.SaveChangesAsync();

        var controller = new ProjektController(db, TestDbHelper.CreateLogger<ProjektController>())
        {
            ControllerContext = Kontext(_tenantA, UserA)
        };

        var fremd = await controller.AssignBenutzer(projekt.Id, new List<string> { UserB });
        var forbidden = Assert.IsType<ObjectResult>(fremd);
        Assert.Equal(403, forbidden.StatusCode);

        var eigen = await controller.AssignBenutzer(projekt.Id, new List<string> { UserA });
        Assert.IsType<OkObjectResult>(eigen);
    }

    [Fact]
    public async Task Ticket_Create_RejectsForeignKunde()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremderKunde = new Kunde { MandantId = _tenantB, Unternehmen = "Fremd AG" };
        db.Kunden.Add(fremderKunde);
        await db.SaveChangesAsync();

        var dto = new TicketRequestDto
        {
            Titel = "Test",
            Beschreibung = "Test",
            Prioritaet = "Hoch",
            Kategorie = "ATM",
            KundeId = fremderKunde.Id
        };

        var result = await TicketController(db).Create(dto);
        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task Ticket_Create_RejectsForeignAssignee()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Eigen AG" };
        db.Kunden.Add(kunde);
        db.Users.AddRange(NeuerBenutzer(UserA, _tenantA), NeuerBenutzer(UserB, _tenantB));
        await db.SaveChangesAsync();

        var dto = new TicketRequestDto
        {
            Titel = "Test",
            Beschreibung = "Test",
            Prioritaet = "Hoch",
            Kategorie = "ATM",
            KundeId = kunde.Id,
            ZugewiesenAnId = UserB
        };

        var result = await TicketController(db).Create(dto);
        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task Ticket_Create_Succeeds_WithOwnTenantReferences()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Eigen AG" };
        db.Kunden.Add(kunde);
        db.Users.Add(NeuerBenutzer(UserA, _tenantA));
        await db.SaveChangesAsync();

        var dto = new TicketRequestDto
        {
            Titel = "Test",
            Beschreibung = "Test",
            Prioritaet = "Hoch",
            Kategorie = "ATM",
            KundeId = kunde.Id,
            ZugewiesenAnId = UserA
        };

        var result = await TicketController(db).Create(dto);
        Assert.IsType<CreatedAtActionResult>(result);
    }

    [Fact]
    public async Task Ticket_GetById_MasksForeignTenantAssignee()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Users.AddRange(NeuerBenutzer(UserA, _tenantA), NeuerBenutzer(UserB, _tenantB));
        var kunde = new Kunde { MandantId = _tenantA, Unternehmen = "Eigen AG" };
        db.Kunden.Add(kunde);

        // Eski kayıtlardan kalmış yabancı kiracı atamasını simüle eder.
        var ticket = new Ticket
        {
            MandantId = _tenantA,
            Titel = "Alt kayıt",
            Beschreibung = "Test",
            Status = "Offen",
            Prioritaet = "Hoch",
            Kategorie = "ATM",
            KundeId = kunde.Id,
            ZugewiesenAnId = UserB
        };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var result = await TicketController(db).GetById(ticket.Id);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Null(ok.Value!.GetType().GetProperty("ZugewiesenAn")!.GetValue(ok.Value));
    }

    [Fact]
    public async Task Chat_DirektChat_RejectsForeignTenantUser()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Users.AddRange(
            NeuerBenutzer(UserA, _tenantA),
            NeuerBenutzer(UserA2, _tenantA),
            NeuerBenutzer(UserB, _tenantB));
        await db.SaveChangesAsync();

        var controller = new ChatController(
            db,
            FakeFileStorage(),
            new Mock<IHubContext<ChatHub>>().Object)
        {
            ControllerContext = Kontext(_tenantA, UserA)
        };

        var result = await controller.GetOrCreateDirektChat(UserB);
        Assert.IsType<NotFoundObjectResult>(result);

        var eigen = await controller.GetOrCreateDirektChat(UserA2);
        Assert.IsType<OkObjectResult>(eigen);
    }

    [Fact]
    public async Task TicketNachricht_Create_RejectsForeignTicket()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremdesTicket = new Ticket
        {
            MandantId = _tenantB,
            Titel = "Fremd",
            Beschreibung = "Test",
            Status = "Offen",
            Prioritaet = "Hoch",
            Kategorie = "ATM",
            KundeId = Guid.NewGuid()
        };
        db.Tickets.Add(fremdesTicket);
        await db.SaveChangesAsync();

        var controller = new TicketNachrichtController(db, TestDbHelper.CreateLogger<TicketNachrichtController>())
        {
            ControllerContext = Kontext(_tenantA, UserA)
        };

        var result = await controller.Create(new TicketNachrichtRequestDto
        {
            TicketId = fremdesTicket.Id,
            Inhalt = "Test"
        });

        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }

    [Fact]
    public async Task Ansprechpartner_Create_RejectsForeignKunde()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremderKunde = new Kunde { MandantId = _tenantB, Unternehmen = "Fremd AG" };
        db.Kunden.Add(fremderKunde);
        await db.SaveChangesAsync();

        var controller = new AnsprechpartnerController(db, TestDbHelper.CreateLogger<AnsprechpartnerController>(), TestDbHelper.CreateCrmOptions())
        {
            ControllerContext = Kontext(_tenantA, UserA)
        };

        var result = await controller.Create(new AnsprechpartnerRequestDto
        {
            KundeId = fremderKunde.Id,
            Name = "Test"
        });

        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, forbidden.StatusCode);
    }
}
