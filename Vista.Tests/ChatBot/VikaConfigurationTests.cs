using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Vista.Core.Options;
using Vista.Core.Services.ChatBot;
using Xunit;

namespace Vista.Tests.ChatBot;

public class VikaConfigurationTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _antwort;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> antwort) => _antwort = antwort;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_antwort(request));
    }

    private static HttpResponseMessage TagsAntwort(params string[] modelle)
    {
        var json = "{\"models\":[" + string.Join(",", modelle.Select(m => $"{{\"name\":\"{m}\"}}")) + "]}";
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private static VikaStatusService ErstelleService(
        Func<HttpRequestMessage, HttpResponseMessage> antwort,
        string model = "qwen2.5:7b",
        string embedding = "nomic-embed-text")
    {
        var options = Options.Create(new VikaOptions
        {
            OllamaEndpoint = "http://ollama:11434",
            Model = model,
            EmbeddingModel = embedding
        });
        return new VikaStatusService(new HttpClient(new StubHandler(antwort)), options);
    }

    [Fact]
    public async Task Status_MeldetInstalliertesModell()
    {
        var service = ErstelleService(_ => TagsAntwort("qwen2.5:7b", "nomic-embed-text:latest"));

        var status = await service.PruefenAsync();

        Assert.True(status.OllamaErreichbar);
        Assert.True(status.ModellInstalliert);
        Assert.True(status.EmbeddingModellInstalliert);
        Assert.Empty(status.Fehler);
    }

    [Fact]
    public async Task Status_MeldetFehlendesModell()
    {
        var service = ErstelleService(_ => TagsAntwort("llama3.2:3b"));

        var status = await service.PruefenAsync();

        Assert.True(status.OllamaErreichbar);
        Assert.False(status.ModellInstalliert);
        Assert.Contains(status.Fehler, f => f.Contains("qwen2.5:7b"));
    }

    [Fact]
    public async Task Status_PrueftApiTagsEndpunkt()
    {
        Uri? angefragt = null;
        var service = ErstelleService(request =>
        {
            angefragt = request.RequestUri;
            return TagsAntwort("qwen2.5:7b", "nomic-embed-text");
        });

        await service.PruefenAsync();

        Assert.NotNull(angefragt);
        Assert.Equal("http://ollama:11434/api/tags", angefragt!.ToString());
    }

    [Fact]
    public async Task Status_MeldetNichtErreichbaresOllama()
    {
        var service = ErstelleService(_ => throw new HttpRequestException("Verbindung abgelehnt"));

        var status = await service.PruefenAsync();

        Assert.False(status.OllamaErreichbar);
        Assert.False(status.ModellInstalliert);
        Assert.Contains(status.Fehler, f => f.Contains("nicht erreichbar"));
    }

    [Fact]
    public void Optionen_ValidierenFehlerhafteWerte()
    {
        var options = new VikaOptions
        {
            OllamaEndpoint = "kein-url",
            Model = " ",
            Rag = new VikaRagOptions { MinRelevance = 1.5, MaxPartitions = 0 },
            Generation = new VikaGenerationOptions { MaxTokens = 0, Temperature = 3 }
        };

        var fehler = options.Validierungsfehler();

        Assert.Contains(fehler, f => f.Contains("OllamaEndpoint"));
        Assert.Contains(fehler, f => f.Contains("Model"));
        Assert.Contains(fehler, f => f.Contains("MinRelevance"));
        Assert.Contains(fehler, f => f.Contains("MaxPartitions"));
        Assert.Contains(fehler, f => f.Contains("MaxTokens"));
        Assert.Contains(fehler, f => f.Contains("Temperature"));
    }

    [Fact]
    public void Optionen_AkzeptierenGueltigeWerte()
    {
        var options = new VikaOptions();
        Assert.Empty(options.Validierungsfehler());
    }
}
