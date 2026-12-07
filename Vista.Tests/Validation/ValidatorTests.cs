using Vista.Core.DTOs.Abonnement;
using Vista.Core.DTOs.Ansprechpartner;
using Vista.Core.DTOs.Auth;
using Vista.Core.DTOs.Benutzer;
using Vista.Core.DTOs.Kunde;
using Vista.Core.DTOs.Ticket;
using Vista.Core.DTOs.Zahlung;
using Vista.Core.Enums;
using Vista.Core.Validators.Abonnement;
using Vista.Core.Validators.Ansprechpartner;
using Vista.Core.Validators.Auth;
using Vista.Core.Validators.Benutzer;
using Vista.Core.Validators.Kunde;
using Vista.Core.Validators.Ticket;
using Vista.Core.Validators.Zahlung;

namespace Vista.Tests.Validation;

public class ValidatorTests
{
    [Fact]
    public void LoginRequestDtoValidator_RejectsInvalidEmailAndShortPassword()
    {
        var validator = new LoginRequestDtoValidator();

        var result = validator.Validate(new LoginRequestDto { Email = "kein-email", Passwort = "123" });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginRequestDto.Email));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginRequestDto.Passwort));
    }

    [Fact]
    public void KundeRequestDtoValidator_RejectsEmptyRequiredFields()
    {
        var validator = new KundeRequestDtoValidator();

        var result = validator.Validate(new KundeRequestDto { Email = "ungueltig" });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(KundeRequestDto.Unternehmen));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(KundeRequestDto.Email));
    }

    [Fact]
    public void TicketRequestDtoValidator_RejectsEmptyTitel()
    {
        var validator = new TicketRequestDtoValidator();

        var result = validator.Validate(new TicketRequestDto { Prioritaet = "Hoch", Kategorie = "Support" });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(TicketRequestDto.Titel));
    }

    [Fact]
    public void ZahlungRequestDtoValidator_AcceptsValidPayment()
    {
        var validator = new ZahlungRequestDtoValidator();

        var result = validator.Validate(new ZahlungRequestDto
        {
            Betrag = 149.90m,
            IBAN = "DE89370400440532013000",
            Hinweise = "Erste Rate"
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ZahlungRequestDtoValidator_RejectsNonPositiveBetragAndInvalidIban()
    {
        var validator = new ZahlungRequestDtoValidator();

        var result = validator.Validate(new ZahlungRequestDto { Betrag = 0m, IBAN = "12-INVALID" });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ZahlungRequestDto.Betrag));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ZahlungRequestDto.IBAN));
    }

    [Fact]
    public void AbonnementRequestDtoValidator_RejectsEndDatumBeforeStartDatum()
    {
        var validator = new AbonnementRequestDtoValidator();

        var result = validator.Validate(new AbonnementRequestDto
        {
            Plan = AbonnementPlan.Basis,
            PlanName = "Basis",
            Preis = 29.99m,
            StartDatum = new DateTime(2026, 1, 10),
            EndDatum = new DateTime(2026, 1, 1)
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(AbonnementRequestDto.EndDatum));
    }

    [Fact]
    public void AbonnementRequestDtoValidator_AcceptsValidSubscription()
    {
        var validator = new AbonnementRequestDtoValidator();

        var result = validator.Validate(new AbonnementRequestDto
        {
            Plan = AbonnementPlan.Professional,
            PlanName = "Professional",
            Preis = 79.99m,
            StartDatum = new DateTime(2026, 1, 1)
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void AnsprechpartnerRequestDtoValidator_RejectsMissingKundeAndName()
    {
        var validator = new AnsprechpartnerRequestDtoValidator();

        var result = validator.Validate(new AnsprechpartnerRequestDto { Email = "keine-mail" });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(AnsprechpartnerRequestDto.KundeId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(AnsprechpartnerRequestDto.Name));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(AnsprechpartnerRequestDto.Email));
    }

    [Fact]
    public void BenutzerCreateDtoValidator_RejectsShortPasswordAndInvalidEmail()
    {
        var validator = new BenutzerCreateDtoValidator();

        var result = validator.Validate(new BenutzerCreateDto
        {
            Email = "ungueltig",
            Passwort = "kurz",
            Vorname = "Max",
            Nachname = "Muster"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(BenutzerCreateDto.Email));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(BenutzerCreateDto.Passwort));
    }

    [Fact]
    public void BenutzerUpdateDtoValidator_AcceptsValidUpdate()
    {
        var validator = new BenutzerUpdateDtoValidator();

        var result = validator.Validate(new BenutzerUpdateDto
        {
            Vorname = "Max",
            Nachname = "Muster",
            Rolle = "Manager"
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void TicketNachrichtRequestDtoValidator_RejectsEmptyInhalt()
    {
        var validator = new TicketNachrichtRequestDtoValidator();

        var result = validator.Validate(new TicketNachrichtRequestDto { TicketId = Guid.NewGuid() });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(TicketNachrichtRequestDto.Inhalt));
    }
}
