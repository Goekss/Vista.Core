using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Vista.Core.Data;
using Vista.Core.DTOs.Common;
using Vista.Core.DTOs.Filiale;
using Vista.Core.Extensions;
using Vista.Core.Models;
using Vista.Core.Options;

namespace Vista.Core.Controllers;

/// <summary>
/// TR: Kunde → Filiale → Ansprechpartner zincirinin şube kısmı.
/// DE: Filialen der Kette Kunde → Filiale → Ansprechpartner.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class FilialeController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<FilialeController> _logger;
    private readonly CrmOptions _crm;

    public FilialeController(
        AppDbContext db,
        ILogger<FilialeController> logger,
        IOptions<CrmOptions> crmOptions)
    {
        _db = db;
        _logger = logger;
        _crm = crmOptions.Value;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? size = null,
        [FromQuery] string? search = null)
    {
        var take = size ?? pageSize;
        if (page < 1) page = 1;
        if (take is < 1 or > 200) take = 20;

        var query = _db.Filialen.Where(f => !f.IstGeloescht).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(f => f.Name.Contains(search) || f.Adresse.Contains(search));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(f => f.Name)
            .Skip((page - 1) * take)
            .Take(take)
            .Select(f => new FilialeResponseDto
            {
                Id = f.Id,
                MandantId = f.MandantId,
                Name = f.Name,
                Adresse = f.Adresse,
                Telefon = f.Telefon,
                KundeId = f.KundeId,
                KundeName = f.Kunde != null ? f.Kunde.Unternehmen : string.Empty,
                AnsprechpartnerAnzahl = f.Ansprechpartner.Count(a => !a.IstGeloescht)
            })
            .ToListAsync();

        return Ok(new PagedResult<FilialeResponseDto>
        {
            Items = items,
            PageNumber = page,
            PageSize = take,
            TotalCount = total
        });
    }

    [HttpGet("kunde/{kundeId}")]
    public async Task<IActionResult> GetByKunde(Guid kundeId)
    {
        var items = await _db.Filialen
            .Where(f => f.KundeId == kundeId && !f.IstGeloescht)
            .OrderBy(f => f.Name)
            .Select(f => new FilialeResponseDto
            {
                Id = f.Id,
                MandantId = f.MandantId,
                Name = f.Name,
                Adresse = f.Adresse,
                Telefon = f.Telefon,
                KundeId = f.KundeId,
                KundeName = f.Kunde != null ? f.Kunde.Unternehmen : string.Empty,
                AnsprechpartnerAnzahl = f.Ansprechpartner.Count(a => !a.IstGeloescht)
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var f = await _db.Filialen
            .Where(x => x.Id == id && !x.IstGeloescht)
            .Select(x => new FilialeResponseDto
            {
                Id = x.Id,
                MandantId = x.MandantId,
                Name = x.Name,
                Adresse = x.Adresse,
                Telefon = x.Telefon,
                KundeId = x.KundeId,
                KundeName = x.Kunde != null ? x.Kunde.Unternehmen : string.Empty,
                AnsprechpartnerAnzahl = x.Ansprechpartner.Count(a => !a.IstGeloescht)
            })
            .FirstOrDefaultAsync();

        if (f is null) return NotFound(new { Nachricht = "Filiale nicht gefunden." });
        return Ok(f);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] FilialeRequestDto dto)
    {
        var mandantId = User.GetMandantId();
        if (mandantId is null) return BadRequest(new { Nachricht = "MandantId fehlt." });

        if (!await _db.KundeGehoertZumMandantenAsync(dto.KundeId))
            return StatusCode(403, new { Nachricht = "Kunde gehört nicht zum Mandanten." });

        var filiale = new Filiale
        {
            MandantId = mandantId.Value,
            KundeId = dto.KundeId,
            Name = dto.Name.Trim(),
            Adresse = dto.Adresse,
            Telefon = dto.Telefon
        };

        _db.Filialen.Add(filiale);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Filiale erstellt | Id: {Id} | KundeId: {KundeId}", filiale.Id, filiale.KundeId);
        return CreatedAtAction(nameof(GetById), new { id = filiale.Id }, new { filiale.Id });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] FilialeRequestDto dto)
    {
        var filiale = await _db.Filialen.FirstOrDefaultAsync(f => f.Id == id && !f.IstGeloescht);
        if (filiale is null) return NotFound(new { Nachricht = "Filiale nicht gefunden." });

        if (dto.KundeId != filiale.KundeId && !await _db.KundeGehoertZumMandantenAsync(dto.KundeId))
            return StatusCode(403, new { Nachricht = "Kunde gehört nicht zum Mandanten." });

        filiale.KundeId = dto.KundeId;
        filiale.Name = dto.Name.Trim();
        filiale.Adresse = dto.Adresse;
        filiale.Telefon = dto.Telefon;
        filiale.AktualisiertAm = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Filiale aktualisiert | Id: {Id}", id);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var filiale = await _db.Filialen.FirstOrDefaultAsync(f => f.Id == id && !f.IstGeloescht);
        if (filiale is null) return NotFound(new { Nachricht = "Filiale nicht gefunden." });

        if (_crm.StrengeStruktur)
        {
            var weitereFilialen = await _db.Filialen
                .CountAsync(f => f.KundeId == filiale.KundeId && f.Id != filiale.Id && !f.IstGeloescht);

            if (weitereFilialen == 0)
            {
                return Conflict(new
                {
                    Nachricht = "Ein Kunde muss mindestens eine Filiale behalten. Bitte zuerst eine weitere Filiale anlegen."
                });
            }
        }

        filiale.IstGeloescht = true;
        filiale.AktualisiertAm = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Filiale soft-deleted | Id: {Id}", id);
        return NoContent();
    }
}
