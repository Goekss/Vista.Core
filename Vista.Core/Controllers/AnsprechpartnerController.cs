using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Vista.Core.Data;
using Vista.Core.DTOs.Ansprechpartner;
using Vista.Core.Extensions;
using Vista.Core.Models;
using Vista.Core.Options;

namespace Vista.Core.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AnsprechpartnerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<AnsprechpartnerController> _logger;
    private readonly CrmOptions _crm;

    public AnsprechpartnerController(
        AppDbContext db,
        ILogger<AnsprechpartnerController> logger,
        IOptions<CrmOptions> crmOptions)
    {
        _db = db;
        _logger = logger;
        _crm = crmOptions.Value;
    }

    [HttpGet("kunde/{kundeId}")]
    public async Task<IActionResult> GetByKunde(Guid kundeId)
    {
        var list = await _db.Ansprechpartner
            .Where(a => a.KundeId == kundeId && !a.IstGeloescht)
            .OrderBy(a => a.Name)
            .Select(a => new
            {
                a.Id,
                a.Name,
                a.Telefon,
                a.Email,
                a.Abteilung,
                a.KundeId,
                a.FilialeId
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var a = await _db.Ansprechpartner.FirstOrDefaultAsync(x => x.Id == id && !x.IstGeloescht);
        if (a is null) return NotFound(new { Nachricht = "Ansprechpartner nicht gefunden." });

        return Ok(new { a.Id, a.Name, a.Telefon, a.Email, a.Abteilung, a.KundeId, a.FilialeId });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AnsprechpartnerRequestDto dto)
    {
        var mandantId = User.GetMandantId();
        if (mandantId is null) return BadRequest(new { Nachricht = "MandantId fehlt." });

        if (!await _db.KundeGehoertZumMandantenAsync(dto.KundeId))
            return StatusCode(403, new { Nachricht = "Kunde gehört nicht zum Mandanten." });
        if (dto.FilialeId.HasValue && !await _db.FilialeGehoertZumMandantenAsync(dto.FilialeId.Value))
            return StatusCode(403, new { Nachricht = "Filiale gehört nicht zum Mandanten." });

        var ap = new Ansprechpartner
        {
            MandantId = mandantId.Value,
            KundeId = dto.KundeId,
            FilialeId = dto.FilialeId,
            Name = dto.Name,
            Telefon = dto.Telefon,
            Email = dto.Email,
            Abteilung = dto.Abteilung
        };

        _db.Ansprechpartner.Add(ap);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Ansprechpartner erstellt | Id: {Id}", ap.Id);
        return CreatedAtAction(nameof(GetById), new { id = ap.Id }, new { ap.Id });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] AnsprechpartnerRequestDto dto)
    {
        var ap = await _db.Ansprechpartner.FirstOrDefaultAsync(x => x.Id == id && !x.IstGeloescht);
        if (ap is null) return NotFound(new { Nachricht = "Ansprechpartner nicht gefunden." });

        if (dto.FilialeId.HasValue && !await _db.FilialeGehoertZumMandantenAsync(dto.FilialeId.Value))
            return StatusCode(403, new { Nachricht = "Filiale gehört nicht zum Mandanten." });

        // TR: Son irtibat kişisi başka bir şubeye taşınamaz (şube irtibatsız kalmamalı).
        // DE: Der letzte Ansprechpartner darf nicht in eine andere Filiale verschoben werden.
        if (_crm.StrengeStruktur
            && ap.FilialeId != dto.FilialeId
            && ap.FilialeId.HasValue
            && await IstLetzterAnsprechpartnerDerFilialeAsync(ap))
        {
            return Conflict(new
            {
                Nachricht = "Diese Filiale muss mindestens einen Ansprechpartner behalten. Bitte zuerst einen weiteren Ansprechpartner anlegen."
            });
        }

        ap.Name = dto.Name;
        ap.Telefon = dto.Telefon;
        ap.Email = dto.Email;
        ap.Abteilung = dto.Abteilung;
        ap.FilialeId = dto.FilialeId;
        ap.AktualisiertAm = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Ansprechpartner aktualisiert | Id: {Id}", id);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var ap = await _db.Ansprechpartner.FirstOrDefaultAsync(x => x.Id == id && !x.IstGeloescht);
        if (ap is null) return NotFound(new { Nachricht = "Ansprechpartner nicht gefunden." });

        if (_crm.StrengeStruktur && await IstLetzterAnsprechpartnerDerFilialeAsync(ap))
        {
            return Conflict(new
            {
                Nachricht = "Diese Filiale muss mindestens einen Ansprechpartner behalten. Bitte zuerst einen weiteren Ansprechpartner anlegen."
            });
        }

        ap.IstGeloescht = true;
        ap.AktualisiertAm = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Ansprechpartner soft-deleted | Id: {Id}", id);
        return NoContent();
    }

    private async Task<bool> IstLetzterAnsprechpartnerDerFilialeAsync(Ansprechpartner ap)
    {
        if (!ap.FilialeId.HasValue)
            return false;

        var weitere = await _db.Ansprechpartner
            .CountAsync(x => x.FilialeId == ap.FilialeId && x.Id != ap.Id && !x.IstGeloescht);

        return weitere == 0;
    }
}
