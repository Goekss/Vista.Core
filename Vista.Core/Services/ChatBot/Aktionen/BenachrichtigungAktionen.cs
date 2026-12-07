using System.Net.Mail;
using Vista.Core.Models;

namespace Vista.Core.Services.ChatBot.Aktionen;

public class MailSendenHandler : IVikaAktionsHandler
{
    private readonly IEmailService _emailService;

    public MailSendenHandler(IEmailService emailService) => _emailService = emailService;

    public string Typ => VikaAktionTypen.MailSenden;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<MailParameter>(aktion);

        if (!IstGueltigeEmail(p.An))
            throw new InvalidOperationException($"Ungültige E-Mail-Adresse: '{p.An}'.");
        if (string.IsNullOrWhiteSpace(p.Betreff))
            throw new InvalidOperationException("Betreff fehlt.");

        await _emailService.SendenAsync(p.An, p.Betreff, p.Inhalt);
        return $"E-Mail an {p.An} gesendet (Betreff: {p.Betreff}).";
    }

    private static bool IstGueltigeEmail(string? wert)
        => !string.IsNullOrWhiteSpace(wert) && MailAddress.TryCreate(wert, out _);
}

public class SmsSendenHandler : IVikaAktionsHandler
{
    private readonly ISmsService _smsService;

    public SmsSendenHandler(ISmsService smsService) => _smsService = smsService;

    public string Typ => VikaAktionTypen.SmsSenden;

    public async Task<string> AusfuehrenAsync(VikaAktion aktion, CancellationToken cancellationToken = default)
    {
        var p = VikaAktionParameter.Lesen<SmsParameter>(aktion);

        if (string.IsNullOrWhiteSpace(p.Telefon))
            throw new InvalidOperationException("Telefonnummer fehlt.");
        if (string.IsNullOrWhiteSpace(p.Text))
            throw new InvalidOperationException("SMS-Text fehlt.");

        await _smsService.SendenAsync(p.Telefon, p.Text, cancellationToken);
        return $"SMS an {p.Telefon} gesendet.";
    }
}
