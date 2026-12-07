namespace Vista.Core.Services;

/// <summary>
/// TR: Test edilebilirlik için e-posta soyutlaması.
/// DE: E-Mail-Abstraktion für Testbarkeit.
/// </summary>
public interface IEmailService
{
    Task SendVerificationCodeAsync(string empfaengerEmail, string code);
    Task SendStatusChangeAsync(string empfaengerEmail, string ticketTitel, string alterStatus, string neuerStatus);
    Task SendenAsync(string empfaengerEmail, string betreff, string htmlInhalt);
}

/// <summary>
/// TR: SMS sağlayıcı soyutlaması. Varsayılan uygulama yalnızca log yazar (dış servis yok).
/// DE: SMS-Provider-Abstraktion. Die Standardimplementierung protokolliert nur (kein externer Dienst).
/// </summary>
public interface ISmsService
{
    Task SendenAsync(string telefon, string text, CancellationToken cancellationToken = default);
}

public class LogSmsService : ISmsService
{
    private readonly ILogger<LogSmsService> _logger;

    public LogSmsService(ILogger<LogSmsService> logger) => _logger = logger;

    public Task SendenAsync(string telefon, string text, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("SMS (Log-Modus) an {Telefon}: {Text}", telefon, text);
        return Task.CompletedTask;
    }
}
