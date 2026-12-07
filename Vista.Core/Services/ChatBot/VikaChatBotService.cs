using System.Text;
using System.Text.RegularExpressions;
using Microsoft.KernelMemory;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Ollama;
using Vista.Core.DTOs.ChatBot;
using Vista.Core.Plugins;

namespace Vista.Core.Services.ChatBot;

public class VikaChatBotService
{
    private readonly Kernel _kernel;
    private readonly IKernelMemory _memory;
    private readonly IChatCompletionService _chat;
    private readonly ChatInputFilter _inputFilter;
    private readonly ChatOutputFilter _outputFilter;
    private readonly ChatRateLimiter _rateLimiter;
    private readonly KundePlugin _kundePlugin;
    private readonly TicketPlugin _ticketPlugin;
    private readonly ProjektPlugin _projektPlugin;
    private readonly VikaPluginSammlung _pluginSammlung;
    private readonly ILogger<VikaChatBotService> _logger;
    private readonly IConfiguration _configuration;

    private static readonly Lazy<string> _systemPrompt = new(() =>
    {
        var pfad = Path.Combine(AppContext.BaseDirectory, ".VikaRules.md");
        return File.Exists(pfad)
            ? File.ReadAllText(pfad)
            : "You are VIKA. Reply concisely and do not fabricate facts.";
    });

    private string SystemPrompt => _systemPrompt.Value;

    public VikaChatBotService(
        Kernel kernel,
        IKernelMemory memory,
        IChatCompletionService chat,
        ChatInputFilter inputFilter,
        ChatOutputFilter outputFilter,
        ChatRateLimiter rateLimiter,
        KundePlugin kundePlugin,
        TicketPlugin ticketPlugin,
        ProjektPlugin projektPlugin,
        VikaPluginSammlung pluginSammlung,
        IConfiguration configuration,
        ILogger<VikaChatBotService> logger)
    {
        _kernel = kernel;
        _memory = memory;
        _chat = chat;
        _inputFilter = inputFilter;
        _outputFilter = outputFilter;
        _rateLimiter = rateLimiter;
        _kundePlugin = kundePlugin;
        _ticketPlugin = ticketPlugin;
        _projektPlugin = projektPlugin;
        _pluginSammlung = pluginSammlung;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ChatBotResponseDto> FrageStellen(string nachricht, Guid mandantId)
    {
        var validierung = await VorPruefung(nachricht, mandantId);
        if (!validierung.IstErlaubt)
            return new ChatBotResponseDto { Antwort = validierung.Fehlermeldung, RelevanzScore = 0 };

        var sprachPolicy = EvaluateLanguagePolicy(nachricht);
        if (!string.IsNullOrWhiteSpace(sprachPolicy.ForcedReply))
        {
            return new ChatBotResponseDto
            {
                Antwort = sprachPolicy.ForcedReply!,
                Quelle = "LanguagePolicy",
                RelevanzScore = 1
            };
        }

        var route = BestimmeRoute(nachricht);
        var rag = route == AnfrageRoute.Data
            ? await HoleRagKontext(nachricht, mandantId)
            : new RagContext(false, null, "LLM", 0d);


        // TR: Ajan yetenekleri (okuma + onaylı yazma) her iki rotada da açık.
        // DE: Agent-Fähigkeiten (Lesen + freigabepflichtiges Schreiben) sind in beiden Routen aktiv.
        const bool allowTools = true;
        var history = ErstelleHistory(nachricht, rag.KontextText, sprachPolicy.SystemHint, allowTools);
        var kernel = KernelMitPlugins();
        var settings = ErstelleAusfuehrungseinstellungen(allowTools);

        var result = await _chat.GetChatMessageContentAsync(history, settings, kernel);
        var antwort = FinalSanitize(result.Content ?? "Keine Antwort erhalten.");

        _logger.LogInformation("VIKA | Sync Antwort | Route: {Route} | MandantId: {MandantId} | RAG: {Rag} | Relevanz: {Rel:F2}",
            route, mandantId, rag.HatKontext, rag.BesteRelevanz);

        return new ChatBotResponseDto
        {
            Antwort = antwort,
            Quelle = route == AnfrageRoute.Data ? rag.Quelle : "LLM",
            RelevanzScore = rag.BesteRelevanz
        };
    }

    public async IAsyncEnumerable<string> FrageStreamen(string nachricht, Guid mandantId)
    {
        var validierung = await VorPruefung(nachricht, mandantId);
        if (!validierung.IstErlaubt)
        {
            yield return validierung.Fehlermeldung;
            yield break;
        }

        var sprachPolicy = EvaluateLanguagePolicy(nachricht);
        if (!string.IsNullOrWhiteSpace(sprachPolicy.ForcedReply))
        {
            yield return sprachPolicy.ForcedReply!;
            yield break;
        }

        var route = BestimmeRoute(nachricht);
        var rag = route == AnfrageRoute.Data
            ? await HoleRagKontext(nachricht, mandantId)
            : new RagContext(false, null, "LLM", 0d);


        // TR: Ajan yetenekleri (okuma + onaylı yazma) her iki rotada da açık.
        // DE: Agent-Fähigkeiten (Lesen + freigabepflichtiges Schreiben) sind in beiden Routen aktiv.
        const bool allowTools = true;
        var history = ErstelleHistory(nachricht, rag.KontextText, sprachPolicy.SystemHint, allowTools);
        var kernel = KernelMitPlugins();
        var settings = ErstelleAusfuehrungseinstellungen(allowTools);

        var complete = new StringBuilder();
        await foreach (var part in _chat.GetStreamingChatMessageContentsAsync(history, settings, kernel))
        {
            if (!string.IsNullOrEmpty(part.Content))
                complete.Append(part.Content);
        }

        _logger.LogInformation("VIKA Raw Response: '{Raw}'", complete.ToString());
        var final = FinalSanitize(complete.ToString());
        const int chunkSize = 120;
        for (var i = 0; i < final.Length; i += chunkSize)
        {
            var len = Math.Min(chunkSize, final.Length - i);
            yield return final.Substring(i, len);
        }

        _logger.LogInformation("VIKA | Stream Antwort | Route: {Route} | MandantId: {MandantId} | RAG: {Rag} | Relevanz: {Rel:F2} | Laenge: {Len}",
            route, mandantId, rag.HatKontext, rag.BesteRelevanz, final.Length);
    }

    // TR: Her istek için çekirdeği klonlayıp pluginleri ekliyoruz ki istekler izole kalsın.
    // DE: Wir klonen den Kernel pro Request, damit die Plugins für jeden Aufruf isoliert bleiben.
    private Kernel KernelMitPlugins()
    {
        var clone = _kernel.Clone();
        clone.Plugins.AddFromObject(_kundePlugin, "KundePlugin");
        clone.Plugins.AddFromObject(_ticketPlugin, "TicketPlugin");
        clone.Plugins.AddFromObject(_projektPlugin, "ProjektPlugin");
        _pluginSammlung.AlleAnKernel(clone);
        return clone;
    }

    // TR: Mesaj yapay zekaya gitmeden önce prompt injection ve günlük limit kontrolü yapılır.
    // DE: Vorprüfung auf Prompt-Injection und tägliches Kontingent, bevor LLM aufgerufen wird.
    private async Task<(bool IstErlaubt, string Fehlermeldung)> VorPruefung(string nachricht, Guid mandantId)
    {
        var (istErlaubt, grund) = _inputFilter.Validieren(nachricht);
        if (!istErlaubt) return (false, grund);

        var (limitOk, _) = await _rateLimiter.PruefeLimit(mandantId);
        if (!limitOk) return (false, "Tageslimit erreicht. Bitte versuchen Sie es morgen erneut.");

        return (true, string.Empty);
    }

    private ChatHistory ErstelleHistory(string nachricht, string? ragKontext, string? languageHint, bool allowTools)
    {
        var history = new ChatHistory();
        history.AddSystemMessage(SystemPrompt);

        // TR: Modelin "bugün/yarın/3 gün sonra" gibi ifadeleri doğru hesaplaması için gerçek zaman verilir.
        // DE: Damit das Modell relative Zeitangaben korrekt berechnet, bekommt es das echte Datum.
        var (jetzt, zone) = AktuelleZeit();
        history.AddSystemMessage(
            $"Aktuelles Datum und Uhrzeit: {jetzt:dddd, dd.MM.yyyy HH:mm} ({zone}). " +
            "Berechne relative Zeitangaben (heute, morgen, in N Tagen/Stunden) von diesem Zeitpunkt aus. " +
            "Liefere Fälligkeiten/Termine als ISO-8601 (yyyy-MM-ddTHH:mm:ss).");

        if (!string.IsNullOrWhiteSpace(languageHint))
            history.AddSystemMessage(languageHint);

        if (allowTools)
        {
            history.AddSystemMessage(
                "IMPORTANT: You have access to tools to fetch real-time data. " +
                "If a user asks for data (like counts, statuses, or details), you MUST call the appropriate tool. " +
                "DO NOT output any reasoning or thoughts. ONLY output the tool call.");
        }

        if (!string.IsNullOrWhiteSpace(ragKontext))
        {
            history.AddSystemMessage(
                "NUTZE DEN KONTEXT ALS FAKTENQUELLE. " +
                "Wenn im Kontext keine belastbare Information steht, sage klar, dass du es nicht weißt.\n\n" + ragKontext);
        }

        history.AddUserMessage(nachricht);
        return history;
    }

    private (DateTime Zeit, string Zone) AktuelleZeit()
    {
        var zoneId = _configuration["Vika:Zeitzone"];
        if (string.IsNullOrWhiteSpace(zoneId))
            return (DateTime.UtcNow, "UTC");

        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
            return (TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone), zoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            _logger.LogWarning("Unbekannte Zeitzone '{Zone}' — fallback auf UTC.", zoneId);
            return (DateTime.UtcNow, "UTC");
        }
    }

    private OllamaPromptExecutionSettings ErstelleAusfuehrungseinstellungen(bool allowTools)
    {
        return new OllamaPromptExecutionSettings
        {
            FunctionChoiceBehavior = allowTools ? FunctionChoiceBehavior.Auto() : FunctionChoiceBehavior.None(),
            Temperature = _configuration.GetValue<float?>("Vika:Generation:Temperature") ?? 0.0f,
            NumPredict = _configuration.GetValue<int?>("Vika:Generation:MaxTokens") ?? 500
        };
    }

    private async Task<RagContext> HoleRagKontext(string nachricht, Guid mandantId)
    {
        try
        {
            var minRelevanz = _configuration.GetValue<double?>("Vika:Rag:MinRelevance") ?? 0.72;
            var maxPartitionen = _configuration.GetValue<int?>("Vika:Rag:MaxPartitions") ?? 8;
            var maxTextLaenge = _configuration.GetValue<int?>("Vika:Rag:MaxContextChars") ?? 3000;

            var mandantFilter = new MemoryFilter().ByTag("mandantId", mandantId.ToString());
            var suchErgebnis = await _memory.SearchAsync(nachricht, string.Empty, mandantFilter, null, minRelevanz, maxPartitionen);

            if (suchErgebnis.NoResult || suchErgebnis.Results.Count == 0)
                return new RagContext(false, null, "RAG", 0);

            var partitionen = suchErgebnis.Results
                .SelectMany(r => r.Partitions)
                .Where(p => !string.IsNullOrWhiteSpace(p.Text))
                .OrderByDescending(p => p.Relevance)
                .Take(maxPartitionen)
                .ToList();

            if (partitionen.Count == 0)
                return new RagContext(false, null, "RAG", 0);

            var besteRelevanz = partitionen.Max(p => p.Relevance);

            var builder = new StringBuilder();
            foreach (var p in partitionen)
            {
                if (builder.Length >= maxTextLaenge) break;
                var rest = maxTextLaenge - builder.Length;
                var text = p.Text!.Length > rest ? p.Text[..rest] : p.Text!;
                builder.Append("- ").AppendLine(text);
            }

            var quellen = string.Join(", ", suchErgebnis.Results.Select(r => r.DocumentId).Distinct());
            return new RagContext(true, builder.ToString(), $"RAG:{quellen}", besteRelevanz);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "VIKA | RAG Fehler");
            return new RagContext(false, null, "RAG", 0);
        }
    }

    private string FinalSanitize(string text)
    {
        var cleaned = _outputFilter.Filtern(text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
            return "Ich kann dazu aktuell keine klare Antwort geben.";

        cleaned = Regex.Replace(cleaned, @"(?i)would you like.*$", "", RegexOptions.Singleline).Trim();
        cleaned = Regex.Replace(cleaned, @"(?i)i support english, german, french, and italian\.?", "", RegexOptions.Singleline).Trim();

        return cleaned;
    }

    private static AnfrageRoute BestimmeRoute(string nachricht)
    {
        return IstDatenFrage(nachricht) ? AnfrageRoute.Data : AnfrageRoute.Conversation;
    }

    private static bool IstDatenFrage(string nachricht)
    {
        var n = nachricht.ToLowerInvariant();
        string[] dataKeywords =
        [
            "kunde", "kunden", "ticket", "tickets", "projekt", "projekte",
            "anzahl", "count", "liste", "status", "priorität", "prioritaet",
            "offen", "open", "report", "statistik", "details"
        ];

        return dataKeywords.Any(n.Contains);
    }

    private static (string? ForcedReply, string? SystemHint) EvaluateLanguagePolicy(string nachricht)
    {
        var text = nachricht.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return (null, null);

        if (ContainsTurkishChars(text) || Regex.IsMatch(text, @"\b(selam|merhaba|nasıl|nasil|hangi|konus|konuş|orada|ordamsin|bilet|müşteri|musteri|proje)\b", RegexOptions.IgnoreCase))
        {
            return (null, "Yanıtını sadece Türkçe olarak ver. Net, öz ve kurumsal ol.");
        }

        if (Regex.IsMatch(text, @"\b(bonjour|salut|merci|fran[çc]ais)\b", RegexOptions.IgnoreCase))
            return (null, "Reply only in French. One concise answer.");

        if (Regex.IsMatch(text, @"\b(ciao|salve|grazie|italiano)\b", RegexOptions.IgnoreCase))
            return (null, "Reply only in Italian. One concise answer.");

        if (Regex.IsMatch(text, @"\b(hallo|guten|danke|kannst du|deutsch)\b", RegexOptions.IgnoreCase))
            return (null, "Reply only in German. One concise answer.");

        return (null, "Reply only in English. One concise answer.");
    }

    private static bool ContainsTurkishChars(string s)
        => s.IndexOfAny(['ç', 'ğ', 'ı', 'İ', 'ö', 'ş', 'ü', 'Ç', 'Ğ', 'Ö', 'Ş', 'Ü']) >= 0;

    private enum AnfrageRoute
    {
        Conversation,
        Data
    }

    private readonly record struct RagContext(bool HatKontext, string? KontextText, string Quelle, double BesteRelevanz);
}
