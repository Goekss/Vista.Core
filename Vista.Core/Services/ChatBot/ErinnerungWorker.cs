using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Vista.Core.Options;

namespace Vista.Core.Services.ChatBot;

/// <summary>
/// TR: Belirli aralıkla fällige Erinnerungen'ları işler (varsayılan 60 saniye).
/// DE: Verarbeitet fällige Erinnerungen in festem Intervall (Standard 60 Sekunden).
/// </summary>
public class ErinnerungWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly VikaOptions _options;
    private readonly ILogger<ErinnerungWorker> _logger;

    public ErinnerungWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<VikaOptions> options,
        ILogger<ErinnerungWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var sekunden = Math.Max(10, _options.ErinnerungIntervallSekunden);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(sekunden));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var verarbeiter = scope.ServiceProvider.GetRequiredService<ErinnerungVerarbeiter>();
                var anzahl = await verarbeiter.VerarbeitenAsync(DateTime.UtcNow, stoppingToken);
                if (anzahl > 0)
                    _logger.LogInformation("Erinnerungsworker: {Anzahl} Erinnerung(en) verarbeitet.", anzahl);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erinnerungsworker: Verarbeitung fehlgeschlagen.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
