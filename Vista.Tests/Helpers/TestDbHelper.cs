using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Vista.Core.Data;
using Vista.Core.Options;

namespace Vista.Tests.Helpers;

public static class TestDbHelper
{
    private static int _counter;

    public static IOptions<CrmOptions> CreateCrmOptions(bool autoDefaultFiliale = true, bool strengeStruktur = false)
        => Options.Create(new CrmOptions
        {
            AutoDefaultFiliale = autoDefaultFiliale,
            StrengeStruktur = strengeStruktur
        });

    public static AppDbContext CreateContext(Guid? mandantId = null, string? dbName = null)
    {
        dbName ??= $"TestDb_{Interlocked.Increment(ref _counter)}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options, mandantId);
    }

    public static ILogger<T> CreateLogger<T>()
    {
        return new Mock<ILogger<T>>().Object;
    }

    public static HttpContext CreateHttpContext(Guid? mandantId = null, string? benutzerId = null)
    {
        var httpContext = new DefaultHttpContext();
        if (mandantId.HasValue)
        {
            httpContext.Request.Headers["X-Mandant-Id"] = mandantId.Value.ToString();

            var claims = new List<Claim> { new("MandantId", mandantId.Value.ToString()) };
            if (!string.IsNullOrWhiteSpace(benutzerId))
                claims.Add(new Claim(ClaimTypes.NameIdentifier, benutzerId));

            var identity = new ClaimsIdentity(claims, "TestAuth");
            httpContext.User = new ClaimsPrincipal(identity);
        }
        return httpContext;
    }
}
