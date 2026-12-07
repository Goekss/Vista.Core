using System.ComponentModel;
using Microsoft.SemanticKernel;
using Vista.Core.Services.ChatBot;

namespace Vista.Core.Plugins;

public class BenachrichtigungPlugin
{
    private readonly VikaAktionsService _aktionsService;
    private readonly VikaKontext _kontext;

    public BenachrichtigungPlugin(VikaAktionsService aktionsService, VikaKontext kontext)
    {
        _aktionsService = aktionsService;
        _kontext = kontext;
    }

    [KernelFunction("mail_senden")]
    [Description("Sendet eine E-Mail an einen Empfänger. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> MailSenden(
        [Description("Empfänger-E-Mail-Adresse")] string an,
        [Description("Betreff")] string betreff,
        [Description("Inhalt (HTML erlaubt)")] string inhalt,
        CancellationToken cancellationToken = default)
    {
        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");
        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.MailSenden,
            $"E-Mail an {an} senden",
            new MailParameter(an, betreff, inhalt),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }

    [KernelFunction("sms_senden")]
    [Description("Sendet eine SMS an eine Telefonnummer. Erfordert die Freigabe durch den Benutzer.")]
    public async Task<string> SmsSenden(
        [Description("Telefonnummer im internationalen Format")] string telefon,
        [Description("SMS-Text")] string text,
        CancellationToken cancellationToken = default)
    {
        var mandantId = _kontext.MandantId ?? throw new InvalidOperationException("MandantId fehlt.");
        var dto = await _aktionsService.VorschlagenAsync(
            VikaAktionTypen.SmsSenden,
            $"SMS an {telefon} senden",
            new SmsParameter(telefon, text),
            mandantId,
            _kontext.BenutzerId,
            cancellationToken);

        return VikaAktionsAntwort.Vorschlag(dto.Id, dto.Beschreibung);
    }
}
