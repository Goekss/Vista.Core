using System.Collections;
using Microsoft.AspNetCore.Mvc;
using Vista.Core.Controllers;
using Vista.Core.Data;
using Vista.Core.DTOs.Ticket;
using Vista.Core.Models;
using Vista.Tests.Helpers;

namespace Vista.Tests.ControllerTests;

public class TicketNachrichtControllerTests
{
    private const string BenutzerId = "user-1";
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    private TicketNachrichtController CreateController(AppDbContext db)
    {
        return new TicketNachrichtController(db, TestDbHelper.CreateLogger<TicketNachrichtController>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = TestDbHelper.CreateHttpContext(_tenantA, BenutzerId)
            }
        };
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenTicketBelongsToTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var ticket = new Ticket { MandantId = _tenantA, KundeId = Guid.NewGuid(), Titel = "T", Status = "Offen" };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Create(new TicketNachrichtRequestDto { TicketId = ticket.Id, Inhalt = "Hallo" });

        Assert.IsType<CreatedResult>(result);
        var nachricht = Assert.Single(db.TicketNachrichten);
        Assert.Equal(BenutzerId, nachricht.AbsenderId);
        Assert.Equal(_tenantA, nachricht.MandantId);
    }

    [Fact]
    public async Task Create_ReturnsForbidden_WhenTicketBelongsToOtherTenant()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var fremdesTicket = new Ticket { MandantId = _tenantB, KundeId = Guid.NewGuid(), Titel = "Fremd", Status = "Offen" };
        db.Tickets.Add(fremdesTicket);
        await db.SaveChangesAsync();

        var result = await CreateController(db).Create(new TicketNachrichtRequestDto { TicketId = fremdesTicket.Id, Inhalt = "Hallo" });

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, status.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenMandantClaimIsMissing()
    {
        using var db = TestDbHelper.CreateContext(_tenantA);
        var controller = new TicketNachrichtController(db, TestDbHelper.CreateLogger<TicketNachrichtController>())
        {
            ControllerContext = new ControllerContext { HttpContext = TestDbHelper.CreateHttpContext() }
        };

        var result = await controller.Create(new TicketNachrichtRequestDto { TicketId = Guid.NewGuid(), Inhalt = "Hallo" });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetByTicket_ReturnsOnlyMessagesOfCurrentTenant()
    {
        var ticketId = Guid.NewGuid();
        using var db = TestDbHelper.CreateContext(_tenantA);
        db.Users.Add(new Benutzer { Id = BenutzerId, UserName = "user1", Email = "user1@example.com", MandantId = _tenantA.ToString() });
        db.TicketNachrichten.Add(new TicketNachricht { MandantId = _tenantA, TicketId = ticketId, AbsenderId = BenutzerId, Inhalt = "Eigene" });
        db.TicketNachrichten.Add(new TicketNachricht { MandantId = _tenantB, TicketId = ticketId, AbsenderId = "x", Inhalt = "Fremde" });
        await db.SaveChangesAsync();

        var result = await CreateController(db).GetByTicket(ticketId);

        var ok = Assert.IsType<OkObjectResult>(result);
        var list = ((IEnumerable)ok.Value!).Cast<object>().ToList();
        Assert.Single(list);
    }
}
