namespace Vista.Core.DTOs.ChatBot;

/// <summary>
/// TR: Ollama bağlantısı ve yapılandırılmış modelin kurulu olup olmadığını raporlar.
/// DE: Meldet Ollama-Erreichbarkeit und ob das konfigurierte Modell installiert ist.
/// </summary>
public class VikaStatusDto
{
    public string Model { get; set; } = string.Empty;
    public string EmbeddingModel { get; set; } = string.Empty;
    public string OllamaEndpoint { get; set; } = string.Empty;
    public bool OllamaErreichbar { get; set; }
    public bool ModellInstalliert { get; set; }
    public bool EmbeddingModellInstalliert { get; set; }
    public IReadOnlyList<string> InstallierteModelle { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Fehler { get; set; } = Array.Empty<string>();
}
