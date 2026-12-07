namespace Vista.Core.Options;

/// <summary>
/// TR: ViKa (RAG) ayarları. Model adı, endpoint ve üretim limitleri ortam değişkeniyle
///     (Vika__Model vb.) değiştirilebilir; güçlü modele geçiş kod değişikliği gerektirmez.
/// DE: ViKa-Einstellungen. Modell, Endpoint und Limits sind über Umgebungsvariablen
///     (Vika__Model usw.) austauschbar; ein Modellwechsel erfordert keine Codeänderung.
/// </summary>
public class VikaOptions
{
    public const string SectionName = "Vika";

    public string OllamaEndpoint { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3.2:3b";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
    public string? QdrantEndpoint { get; set; }
    public string QdrantApiKey { get; set; } = string.Empty;

    /// <summary>TR: Hatırlatma worker'ının çalışma aralığı. DE: Intervall des Erinnerungsworkers.</summary>
    public int ErinnerungIntervallSekunden { get; set; } = 60;

    public VikaRagOptions Rag { get; set; } = new();
    public VikaGenerationOptions Generation { get; set; } = new();

    public IReadOnlyList<string> Validierungsfehler()
    {
        var fehler = new List<string>();

        if (!Uri.TryCreate(OllamaEndpoint, UriKind.Absolute, out _))
            fehler.Add("Vika:OllamaEndpoint ist keine gültige URL.");

        if (string.IsNullOrWhiteSpace(Model))
            fehler.Add("Vika:Model darf nicht leer sein.");

        if (string.IsNullOrWhiteSpace(EmbeddingModel))
            fehler.Add("Vika:EmbeddingModel darf nicht leer sein.");

        if (Rag.MinRelevance is < 0 or > 1)
            fehler.Add("Vika:Rag:MinRelevance muss zwischen 0 und 1 liegen.");

        if (Rag.MaxPartitions <= 0)
            fehler.Add("Vika:Rag:MaxPartitions muss positiv sein.");

        if (Generation.MaxTokens <= 0)
            fehler.Add("Vika:Generation:MaxTokens muss positiv sein.");

        if (Generation.Temperature is < 0 or > 2)
            fehler.Add("Vika:Generation:Temperature muss zwischen 0 und 2 liegen.");

        if (ErinnerungIntervallSekunden <= 0)
            fehler.Add("Vika:ErinnerungIntervallSekunden muss positiv sein.");

        return fehler;
    }
}

public class VikaRagOptions
{
    public double MinRelevance { get; set; } = 0.72;
    public int MaxPartitions { get; set; } = 8;
    public int MaxContextChars { get; set; } = 3000;
}

public class VikaGenerationOptions
{
    public float Temperature { get; set; }
    public int MaxTokens { get; set; } = 500;
    public float RepeatPenalty { get; set; } = 1.3f;
}
