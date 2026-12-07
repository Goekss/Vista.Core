namespace Vista.Core.Options;

/// <summary>
/// TR: Kunde → Filiale → Ansprechpartner yapısal kuralları.
/// DE: Strukturregeln Kunde → Filiale → Ansprechpartner.
/// </summary>
public class CrmOptions
{
    public const string SectionName = "Crm";

    /// <summary>
    /// TR: Yeni kunde kaydedilirken otomatik bir varsayılan şube ("Hauptsitz") oluşturulur.
    /// DE: Beim Anlegen eines Kunden wird automatisch eine Standardfiliale ("Hauptsitz") erzeugt.
    /// </summary>
    public bool AutoDefaultFiliale { get; set; } = true;

    /// <summary>
    /// TR: Katı kural — bir kundenin son şubesi ve bir şubenin son irtibat kişisi silinemez/taşınamaz.
    /// DE: Strenge Regel — die letzte Filiale eines Kunden und der letzte Ansprechpartner
    ///     einer Filiale dürfen nicht gelöscht/verschoben werden.
    /// </summary>
    public bool StrengeStruktur { get; set; }
}
