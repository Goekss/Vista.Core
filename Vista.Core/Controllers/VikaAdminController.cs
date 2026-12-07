using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vista.Core.DTOs.ChatBot;
using Vista.Core.Enums;
using Vista.Core.Services.ChatBot;

namespace Vista.Core.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class VikaAdminController : ControllerBase
{
    private readonly DataIngestionService _dataIngestionService;
    private readonly VikaChatBotService _vikaService;
    private readonly VikaStatusService _statusService;
    private readonly VikaAktionsService _aktionsService;

    public VikaAdminController(
        DataIngestionService dataIngestionService,
        VikaChatBotService vikaService,
        VikaStatusService statusService,
        VikaAktionsService aktionsService)
    {
        _dataIngestionService = dataIngestionService;
        _vikaService = vikaService;
        _statusService = statusService;
        _aktionsService = aktionsService;
    }

    /// <summary>
    /// TR: Onay bekleyen / sonuçlanmış ViKa yazma işlemlerini listeler.
    /// DE: Listet freigabepflichtige bzw. abgeschlossene ViKa-Schreibaktionen.
    /// </summary>
    [HttpGet("aktionen")]
    public async Task<ActionResult<List<VikaAktionDto>>> Aktionen(
        [FromQuery] VikaAktionStatus? status,
        CancellationToken cancellationToken)
    {
        var aktionen = await _aktionsService.ListeAsync(status, cancellationToken);
        return Ok(aktionen);
    }

    /// <summary>
    /// TR: Kullanıcı onayı sonrası işlemi çalıştırır; ikinci onay işlemi tekrarlamaz.
    /// DE: Führt die Aktion nach Freigabe aus; eine zweite Freigabe wiederholt sie nicht.
    /// </summary>
    [HttpPost("aktionen/{id:guid}/bestaetigen")]
    public async Task<IActionResult> AktionBestaetigen(Guid id, CancellationToken cancellationToken)
    {
        var ergebnis = await _aktionsService.BestaetigenAsync(id, BenutzerId(), cancellationToken);
        if (ergebnis is null)
            return NotFound(new { Nachricht = "Aktion nicht gefunden." });

        return ergebnis.Erfolgreich ? Ok(ergebnis) : Conflict(ergebnis);
    }

    [HttpPost("aktionen/{id:guid}/ablehnen")]
    public async Task<IActionResult> AktionAblehnen(Guid id, CancellationToken cancellationToken)
    {
        var ergebnis = await _aktionsService.AblehnenAsync(id, BenutzerId(), cancellationToken);
        if (ergebnis is null)
            return NotFound(new { Nachricht = "Aktion nicht gefunden." });

        return ergebnis.Status == VikaAktionStatus.Abgelehnt.ToString() ? Ok(ergebnis) : Conflict(ergebnis);
    }

    private string? BenutzerId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;


    /// <summary>
    /// TR: Yapılandırılmış modelin Ollama'da kurulu olup olmadığını raporlar.
    /// DE: Meldet, ob das konfigurierte Modell in Ollama installiert ist.
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<VikaStatusDto>> Status(CancellationToken cancellationToken)
        => Ok(await _statusService.PruefenAsync(cancellationToken));

    [HttpPost("daten-indizieren")]
    public async Task<IActionResult> DatenIndizieren()
    {
        await _dataIngestionService.AlleDatenIndizieren();
        return Ok(new { Message = "Data Ingestion erfolgreich gestartet und abgeschlossen." });
    }

    [HttpPost("test-frage")]
    public async Task<ActionResult<ChatBotResponseDto>> TestFrage([FromBody] ChatBotRequestDto request)
    {
        var mandantIdClaim = User.Claims.FirstOrDefault(c => c.Type == "MandantId");
        if (mandantIdClaim == null || !Guid.TryParse(mandantIdClaim.Value, out var mandantId))
        {
            return BadRequest("MandantId fehlt.");
        }

        var result = await _vikaService.FrageStellen(request.Nachricht, mandantId);
        return Ok(result);
    }
}
