using System.Security.Claims;

namespace Vista.Core.Extensions;

/// <summary>
/// TR: MandantId claim'ine erişim tek noktadan yönetilir; her controller kendi kopyasını taşımaz.
/// DE: Zugriff auf den MandantId-Claim an einer Stelle; Controller halten keine eigenen Kopien.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static Guid? GetMandantId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst("MandantId")?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }

    // Benutzer- und Auth-Vergleiche speichern die MandantId als String.
    public static string? GetMandantIdRoh(this ClaimsPrincipal user)
        => user.FindFirst("MandantId")?.Value;
}
