using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Vista.Core.Models;
using Vista.Core.Services;
using Vista.Tests.Helpers;

namespace Vista.Tests.SecurityTests;

public class JwtServiceTests
{
    private static JwtService CreateService(Vista.Core.Data.AppDbContext db) =>
        new(BuildConfiguration(), db);

    private static IConfiguration BuildConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-0123456789-abcdef",
                ["Jwt:Issuer"] = "VistaTest",
                ["Jwt:Audience"] = "VistaTestClient"
            })
            .Build();

    [Fact]
    public async Task RotateRefreshToken_PreservesRoleClaims()
    {
        var mandantId = Guid.NewGuid();
        using var db = TestDbHelper.CreateContext(mandantId);

        var benutzer = new Benutzer
        {
            Id = "user-1",
            UserName = "user1@example.com",
            Email = "user1@example.com",
            Vorname = "Max",
            Nachname = "Muster",
            Rolle = "SuperAdmin",
            MandantId = mandantId.ToString()
        };
        db.Users.Add(benutzer);

        db.Roles.Add(new IdentityRole { Id = "role-1", Name = "SuperAdmin", NormalizedName = "SUPERADMIN" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = benutzer.Id, RoleId = "role-1" });

        db.RefreshTokens.Add(new RefreshToken
        {
            Token = "refresh-token-1",
            BenutzerId = benutzer.Id,
            AblaufDatum = DateTime.UtcNow.AddDays(1),
            IstWiderrufen = false
        });
        await db.SaveChangesAsync();

        var tokens = await CreateService(db).RotateRefreshTokenAsync("refresh-token-1");

        Assert.NotNull(tokens);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokens!.AccessToken);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "SuperAdmin");
        Assert.Contains(jwt.Claims, c => c.Type == "MandantId" && c.Value == mandantId.ToString());
    }

    [Fact]
    public void GenerateTokens_ContainsRoleAndMandantClaims()
    {
        using var db = TestDbHelper.CreateContext();

        var benutzer = new Benutzer
        {
            Id = "user-2",
            UserName = "user2@example.com",
            Email = "user2@example.com",
            Rolle = "Admin",
            MandantId = "11111111-1111-1111-1111-111111111111"
        };

        var tokens = CreateService(db).GenerateTokens(benutzer, new List<string> { "Admin", "Manager" });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokens.AccessToken);
        var rollen = jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
        Assert.Contains("Admin", rollen);
        Assert.Contains("Manager", rollen);
        Assert.Contains(jwt.Claims, c => c.Type == "Rolle" && c.Value == "Admin");
    }
}
