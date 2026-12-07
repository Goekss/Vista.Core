using System.Text.Json;
using Microsoft.Extensions.Options;
using Vista.Core.DTOs.ChatBot;
using Vista.Core.Options;

namespace Vista.Core.Services.ChatBot;

/// <summary>
/// TR: Yapılandırılmış modelin Ollama üzerinde gerçekten kurulu olup olmadığını doğrular.
///     Model değiştirildikten sonra hatanın erken yakalanmasını sağlar.
/// DE: Prüft, ob das konfigurierte Modell tatsächlich in Ollama installiert ist,
///     damit ein Modellwechsel früh validiert wird.
/// </summary>
public class VikaStatusService
{
    private readonly HttpClient _http;
    private readonly VikaOptions _options;

    public VikaStatusService(HttpClient http, IOptions<VikaOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<VikaStatusDto> PruefenAsync(CancellationToken cancellationToken = default)
    {
        var fehler = _options.Validierungsfehler().ToList();
        var modelle = new List<string>();
        var erreichbar = false;

        try
        {
            var url = $"{_options.OllamaEndpoint.TrimEnd('/')}/api/tags";
            using var response = await _http.GetAsync(url, cancellationToken);
            erreichbar = response.IsSuccessStatusCode;

            if (erreichbar)
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                if (json.RootElement.TryGetProperty("models", out var models) && models.ValueKind == JsonValueKind.Array)
                {
                    foreach (var model in models.EnumerateArray())
                    {
                        var name = model.TryGetProperty("name", out var n) ? n.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(name))
                            modelle.Add(name);
                    }
                }
            }
            else
            {
                fehler.Add($"Ollama antwortete mit Status {(int)response.StatusCode}.");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            fehler.Add($"Ollama ist nicht erreichbar: {ex.Message}");
        }

        var modellInstalliert = IstInstalliert(modelle, _options.Model);
        var embeddingInstalliert = IstInstalliert(modelle, _options.EmbeddingModel);

        if (erreichbar && !modellInstalliert)
            fehler.Add($"Modell '{_options.Model}' ist nicht installiert (ollama pull {_options.Model}).");

        if (erreichbar && !embeddingInstalliert)
            fehler.Add($"Embedding-Modell '{_options.EmbeddingModel}' ist nicht installiert (ollama pull {_options.EmbeddingModel}).");

        return new VikaStatusDto
        {
            Model = _options.Model,
            EmbeddingModel = _options.EmbeddingModel,
            OllamaEndpoint = _options.OllamaEndpoint,
            OllamaErreichbar = erreichbar,
            ModellInstalliert = modellInstalliert,
            EmbeddingModellInstalliert = embeddingInstalliert,
            InstallierteModelle = modelle,
            Fehler = fehler
        };
    }

    // TR: Ollama isimleri "model:tag" biçiminde döner; ":latest" ekini hoş görürüz.
    // DE: Ollama liefert "model:tag"; das Suffix ":latest" wird toleriert.
    private static bool IstInstalliert(IEnumerable<string> installierte, string gesucht)
    {
        if (string.IsNullOrWhiteSpace(gesucht))
            return false;

        var ziel = gesucht.Contains(':') ? gesucht : $"{gesucht}:latest";
        return installierte.Any(m =>
            string.Equals(m, gesucht, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(m, ziel, StringComparison.OrdinalIgnoreCase));
    }
}
