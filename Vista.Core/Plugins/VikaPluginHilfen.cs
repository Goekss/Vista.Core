using System.ComponentModel;
using System.Globalization;
using Vista.Core.Models;

namespace Vista.Core.Plugins;

internal static class VikaPluginHilfen
{
    public static bool TryParseZeitpunkt(string? wert, out DateTime zeit)
    {
        zeit = default;
        if (string.IsNullOrWhiteSpace(wert))
            return false;

        return DateTime.TryParse(wert, CultureInfo.InvariantCulture, DateTimeStyles.None, out zeit)
            || DateTime.TryParse(wert, CultureInfo.CurrentCulture, DateTimeStyles.None, out zeit);
    }

    public static string SpaltenUebersicht() => string.Join(", ", KanbanSpalten.Alle);
}
