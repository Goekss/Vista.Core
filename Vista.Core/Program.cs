using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.SemanticKernel;
using Microsoft.KernelMemory;
using Microsoft.KernelMemory.AI.Ollama;
using Vista.Core.Data;
using Vista.Core.Middleware;
using Vista.Core.Models;
using Vista.Core.Options;
using Vista.Core.Services;
using Vista.Core.Services.ChatBot;
using Vista.Core.Services.ChatBot.Aktionen;
using Vista.Core.Plugins;
using Vista.Core.Validators.Auth;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day, restrictedToMinimumLevel: LogEventLevel.Information)
    .WriteTo.File("Logs/log-error-.txt", rollingInterval: RollingInterval.Day, restrictedToMinimumLevel: LogEventLevel.Error)
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// TR: JWT anahtarı ortam değişkeninde zorunlu. Yer tutucu (placeholder) ile sadece Development çalışır.
// DE: JWT-Schlüssel muss gesetzt sein. Platzhalterwerte sind nur im Development erlaubt.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey == "CHANGE_ME_IN_ENV" || jwtKey == "CHANGE_ME_JWT_KEY")
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Jwt:Key ist nicht konfiguriert. Bitte setzen Sie den Schlüssel über eine Umgebungsvariable.");
    Log.Warning("Jwt:Key verwendet einen Platzhalterwert — nur für Development erlaubt.");
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default"), sqlOpt =>
    {
        sqlOpt.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null);
        sqlOpt.CommandTimeout(30);
    }));

builder.Services.AddIdentity<Benutzer, IdentityRole>(opt =>
{
    opt.Password.RequireDigit = true;
    opt.Password.RequireLowercase = true;
    opt.Password.RequireUppercase = true;
    opt.Password.RequireNonAlphanumeric = true;
    opt.Password.RequiredLength = 8;
    opt.Lockout.MaxFailedAccessAttempts = 3;
    opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    opt.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddAuthentication(opt =>
{
    opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(opt =>
{
    opt.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        ClockSkew = TimeSpan.Zero
    };

    opt.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            else if (context.Request.Cookies.TryGetValue("accessToken", out var token))
            {
                context.Token = token;
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddScoped<JwtService>();

builder.Services.AddStackExchangeRedisCache(opt =>
{
    opt.Configuration = builder.Configuration["Redis:Configuration"];
    opt.InstanceName = "Vista:";
});
builder.Services.AddScoped<ZweiFaktorService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<IEmailService>(sp => sp.GetRequiredService<EmailService>());
builder.Services.AddScoped<ISmsService, LogSmsService>();
builder.Services.AddScoped<FileStorageService>();

// VIKA ChatBot — Semantic Kernel + Ollama (tam kapalı sistem, dış API yok)
builder.Services.Configure<VikaOptions>(builder.Configuration.GetSection(VikaOptions.SectionName));
var vikaConfig = builder.Configuration.GetSection(VikaOptions.SectionName).Get<VikaOptions>() ?? new VikaOptions();
// CRM yapı kuralları (Kunde → Filiale → Ansprechpartner)
builder.Services.Configure<CrmOptions>(builder.Configuration.GetSection(CrmOptions.SectionName));
foreach (var fehler in vikaConfig.Validierungsfehler())
    Log.Warning("VIKA Konfiguration: {Fehler}", fehler);

var ollamaEndpoint = vikaConfig.OllamaEndpoint;
var chatModel = vikaConfig.Model;
var embeddingModel = vikaConfig.EmbeddingModel;

var kernelBuilder = Kernel.CreateBuilder();
// TR: Sağlayıcı konfigürasyondan seçilir: "ollama" (lokal, ücretsiz) veya "openai"
//     (OpenAI-uyumlu herhangi bir endpoint: OpenAI, Groq, LM Studio, vLLM...).
//     Buluta geçiş kod değişikliği değil, sadece ortam değişkeni işidir.
// DE: Provider wird per Konfiguration gewählt: "ollama" (lokal, kostenlos) oder "openai"
//     (jeder OpenAI-kompatible Endpoint). Cloud-Wechsel = reine Konfigurationsfrage.
var aiProvider = (vikaConfig.Provider ?? "ollama").Trim().ToLowerInvariant();
var aiTimeout = TimeSpan.FromMinutes(5);

if (aiProvider == "openai")
{
    var cloudKey = vikaConfig.CloudApiKey;
    if (string.IsNullOrWhiteSpace(cloudKey))
        throw new InvalidOperationException("Vika:CloudApiKey ist nicht gesetzt (Vika:Provider=openai).");

    var cloudEndpoint = new Uri(
        string.IsNullOrWhiteSpace(vikaConfig.CloudEndpoint)
            ? "https://api.openai.com/v1"
            : vikaConfig.CloudEndpoint);
    var cloudHttpClient = new HttpClient { Timeout = aiTimeout };

    kernelBuilder.AddOpenAIChatCompletion(
        modelId: chatModel,
        endpoint: cloudEndpoint,
        apiKey: cloudKey,
        orgId: null,
        serviceId: null,
        httpClient: cloudHttpClient);
    Log.Information("VIKA Chat-Provider: openai ({Endpoint}) | Modell: {Modell}", cloudEndpoint, chatModel);
}
else
{
#pragma warning disable SKEXP0070
    // Ollama CPU'da ilk cevapta modeli yüklerken 100 sn varsayılan zaman aşımını aşabiliyor.
    var ollamaHttpClient = new HttpClient
    {
        BaseAddress = new Uri(ollamaEndpoint),
        Timeout = aiTimeout
    };
    kernelBuilder.AddOllamaChatCompletion(new OllamaSharp.OllamaApiClient(ollamaHttpClient, chatModel));
#pragma warning restore SKEXP0070
    Log.Information("VIKA Chat-Provider: ollama ({Endpoint}) | Modell: {Modell}", ollamaEndpoint, chatModel);
}
var kernel = kernelBuilder.Build();
kernel.AutoFunctionInvocationFilters.Add(new MaxToolCallsFilter());

builder.Services.AddSingleton(kernel);
builder.Services.AddSingleton(kernel.GetRequiredService<Microsoft.SemanticKernel.ChatCompletion.IChatCompletionService>());

// Kernel Memory (RAG) — Qdrant (Production/Cloud) veya SimpleVectorDb (Development)
var qdrantEndpoint = builder.Configuration["Vika:QdrantEndpoint"];
var qdrantApiKey = builder.Configuration["Vika:QdrantApiKey"] ?? string.Empty;
var useQdrant = !string.IsNullOrEmpty(qdrantEndpoint) && builder.Environment.IsProduction();

builder.Services.AddSingleton<IKernelMemory>(sp =>
{
    try
    {
        var ollamaConfig = new OllamaConfig
        {
            Endpoint = ollamaEndpoint,
            TextModel = new OllamaModelConfig(chatModel),
            EmbeddingModel = new OllamaModelConfig(embeddingModel)
        };

        var memoryBuilder = new KernelMemoryBuilder()
            .WithOllamaTextGeneration(ollamaConfig)
            .WithOllamaTextEmbeddingGeneration(ollamaConfig);

        if (useQdrant)
        {
            Log.Information("KernelMemory: Qdrant @ {Endpoint}", qdrantEndpoint);
            memoryBuilder.WithQdrantMemoryDb(qdrantEndpoint!, qdrantApiKey);
        }
        else
        {
            Log.Information("KernelMemory: SimpleVectorDb (Volatile)");
            memoryBuilder.WithSimpleVectorDb(new Microsoft.KernelMemory.MemoryStorage.DevTools.SimpleVectorDbConfig
            {
                StorageType = Microsoft.KernelMemory.FileSystem.DevTools.FileSystemTypes.Volatile
            });
        }

        return memoryBuilder.Build<MemoryServerless>(new KernelMemoryBuilderBuildOptions
        {
            AllowMixingVolatileAndPersistentData = true
        });
    }
    catch (Exception ex)
    {
        Log.Error(ex, "KernelMemory initialisierung fehlgeschlagen.");
        throw;
    }
});

builder.Services.AddScoped<DataIngestionService>(); // RAG aktif

builder.Services.AddSingleton<ChatInputFilter>();
builder.Services.AddSingleton<ChatOutputFilter>();
builder.Services.AddScoped<ChatRateLimiter>();
builder.Services.AddScoped<VikaChatBotService>();
builder.Services.AddHttpClient<VikaStatusService>(client => client.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddScoped<VikaAktionsRegistry>();
builder.Services.AddScoped<VikaAktionsService>();
builder.Services.AddScoped<VikaKontext>();
builder.Services.AddScoped<ErinnerungVerarbeiter>();
builder.Services.AddHostedService<ErinnerungWorker>();

// TR: Onaylandığında çalışan yazma işleyicileri (kanban, rapor, mail, SMS, hatırlatma, toplantı).
// DE: Handler für freigegebene Schreibaktionen (Kanban, Bericht, Mail, SMS, Erinnerung, Termin).
builder.Services.AddScoped<IVikaAktionsHandler, KanbanBoardErstellenHandler>();
builder.Services.AddScoped<IVikaAktionsHandler, KanbanAufgabeErstellenHandler>();
builder.Services.AddScoped<IVikaAktionsHandler, BerichtErstellenHandler>();
builder.Services.AddScoped<IVikaAktionsHandler, MailSendenHandler>();
builder.Services.AddScoped<IVikaAktionsHandler, SmsSendenHandler>();
builder.Services.AddScoped<IVikaAktionsHandler, ErinnerungErstellenHandler>();
builder.Services.AddScoped<IVikaAktionsHandler, TerminErstellenHandler>();

builder.Services.AddScoped<KanbanPlugin>();
builder.Services.AddScoped<BerichtPlugin>();
builder.Services.AddScoped<BenachrichtigungPlugin>();
builder.Services.AddScoped<ErinnerungPlugin>();
builder.Services.AddScoped<TerminPlugin>();
builder.Services.AddScoped<VikaPluginSammlung>();
builder.Services.AddScoped<KundePlugin>();
builder.Services.AddScoped<TicketPlugin>();
builder.Services.AddScoped<ProjektPlugin>();

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestDtoValidator>();
builder.Services.AddSwaggerGen();

// CORS: Frontend origin'lerini config/env üzerinden yönet.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins is not { Length: > 0 })
    Log.Warning("Cors:AllowedOrigins ist nicht konfiguriert — nur http://localhost:5173 wird zugelassen.");
var corsOrigins = (allowedOrigins is { Length: > 0 } ? allowedOrigins : new[] { "http://localhost:5173" })
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(opt => opt.AddPolicy("AllowFrontend", policy =>
{
    policy.WithOrigins(corsOrigins)
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
}));

// Rate Limiting: 500-1000 kullanıcılı ani yüklerde DDoS ve DB kilitlenmesini önler (IP başı 300 istek/dk)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 300,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueLimit = 50,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            }));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);
    await DataSeeder.SeedRolesAndUsersAsync(services);
}

app.UseMiddleware<ExceptionMiddleware>();

// Static files: Logos ve Avatarlar için
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "Storage")),
    RequestPath = "/storage",
    OnPrepareResponse = ctx =>
    {
        // Cache ayarları (1 gün)
        ctx.Context.Response.Headers.Append("Cache-Control", "public,max-age=86400");
    }
});

app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<Vista.Core.Hubs.BenachrichtigungHub>("/hubs/benachrichtigung");
app.MapHub<Vista.Core.Hubs.ChatHub>("/hubs/chat");
app.MapHub<Vista.Core.Hubs.VikaChatBotHub>("/hubs/vika");

app.Run();
