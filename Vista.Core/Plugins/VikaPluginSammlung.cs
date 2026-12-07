using Microsoft.SemanticKernel;

namespace Vista.Core.Plugins;

/// <summary>
/// TR: Ajan plugin'lerini tek noktadan kernel'e ekler (okuma + onaylı yazma yetenekleri).
/// DE: Fügt alle Agent-Plugins zentral zum Kernel hinzu (Lesen + freigabepflichtiges Schreiben).
/// </summary>
public class VikaPluginSammlung
{
    public KanbanPlugin Kanban { get; }
    public BerichtPlugin Bericht { get; }
    public BenachrichtigungPlugin Benachrichtigung { get; }
    public ErinnerungPlugin Erinnerung { get; }
    public TerminPlugin Termin { get; }

    public VikaPluginSammlung(
        KanbanPlugin kanban,
        BerichtPlugin bericht,
        BenachrichtigungPlugin benachrichtigung,
        ErinnerungPlugin erinnerung,
        TerminPlugin termin)
    {
        Kanban = kanban;
        Bericht = bericht;
        Benachrichtigung = benachrichtigung;
        Erinnerung = erinnerung;
        Termin = termin;
    }

    public void AlleAnKernel(Kernel kernel)
    {
        kernel.Plugins.AddFromObject(Kanban, "Kanban");
        kernel.Plugins.AddFromObject(Bericht, "Bericht");
        kernel.Plugins.AddFromObject(Benachrichtigung, "Benachrichtigung");
        kernel.Plugins.AddFromObject(Erinnerung, "Erinnerung");
        kernel.Plugins.AddFromObject(Termin, "Termin");
    }
}
