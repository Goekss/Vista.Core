using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Vista.Core.Data;

namespace Vista.Core.Services.ChatBot;

/// <summary>
/// TR: ViKa plugin'lerinin ihtiyaç duyduğu aktif kiracı ve kullanıcı bilgisi.
/// DE: Aktiver Mandant und Benutzer für die ViKa-Plugins.
/// </summary>
public class VikaKontext
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VikaKontext(AppDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? MandantId => _db.CurrentMandantId;

    public string? BenutzerId =>
        _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}
