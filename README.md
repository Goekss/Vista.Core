# 🌟 Vista.Core — Multi-Tenant CRM & Local AI SaaS Backend

[![Vista CI/CD](https://github.com/Goekss/Vista.Core/actions/workflows/azure-ghactions.yml/badge.svg)](https://github.com/Goekss/Vista.Core/actions/workflows/azure-ghactions.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Ready-2496ED?logo=docker&logoColor=white)
![Architecture](https://img.shields.io/badge/Architecture-Clean%20%26%20Multi--Tenant-green)
![Security](https://img.shields.io/badge/Security-Strict%20Tenant%20Filter%20%2B%202FA-red)
![AI Assistant](https://img.shields.io/badge/AI-Semantic%20Kernel%20%2B%20Ollama-blue)

---

## ☁️ Azure Deployment (CI/CD)

Das Projekt wird automatisiert auf eine **Azure Ubuntu VM** deployed — GitHub Actions baut, pusht nach GHCR und startet die Container per SSH:

```mermaid
flowchart LR
    PUSH["Push to main"] --> CI["GitHub Actions<br/>Build & Test"]
    CI --> DOCKER["Docker Build & Push<br/>ghcr.io/goekss/vista-core"]
    DOCKER --> VM["Azure Ubuntu VM<br/>docker compose up -d"]
```

| # | Job | Aufgabe |
|---|-----|---------|
| 1 | `build-and-test` | `dotnet restore` / `build` / `test` |
| 2 | `build-and-push` | Docker-Image nach GHCR pushen |
| 3 | `deploy` | `docker-compose.azure.yml` per SCP/SSH auf die VM |

**Benötigte Secrets:** `AZURE_VM_HOST`, `AZURE_VM_USER`, `AZURE_VM_SSH_KEY`, `GHCR_PAT` · Workflow: [azure-ghactions.yml](.github/workflows/azure-ghactions.yml)

**Sprache auswählen / Dil Seçin / Choose Language:**  
[🇩🇪 Deutsch](#-deutsch) &nbsp;•&nbsp; [🇹🇷 Türkçe](#-türkçe) &nbsp;•&nbsp; [🇬🇧 English](#-english)

---

<a id="-deutsch"></a>
## 🇩🇪 Deutsch

**Vista.Core** ist ein mandantenfähiges (Multi-Tenant) **CRM- und SaaS-Backend** für kleine und mittlere Unternehmen (KMU) auf Basis von **.NET 9 Web API**. Es ermöglicht die Verwaltung von Kunden, Projekten, Support-Tickets, Echtzeit-Kommunikation und Zahlungsabläufen.  
Besonderes Alleinstellungsmerkmal ist **ViKa**, ein DSGVO-konformer, vollständig **lokal laufender KI-Assistent (RAG)**, der sensible Unternehmensdaten niemals an externe Cloud-Anbieter (wie OpenAI) überträgt.

---

### 🎯 Geschäftsnutzen & Kernziel
Viele bestehende CRM-Systeme leiten Unternehmensdaten an Drittanbieter-Clouds weiter. In regulierten Branchen (Banken, Versicherungen, Recht) stellt dies ein erhebliches Sicherheits- und Compliance-Risiko dar.

**Vista.Core löst dieses Problem durch zwei fundamentale Architekturprinzipien:**
1. **Strikte Mandantenisolierung:** Daten verschiedener Unternehmen sind auf Datenbankebene vollständig getrennt; ein Mandant kann niemals die Daten eines anderen Mandanten einsehen.
2. **100% Lokale KI (ViKa):** RAG (Retrieval-Augmented Generation) läuft autark über lokale Ollama- und Vektor-Container.

---

### 🏗️ Architekturübersicht

```mermaid
flowchart TD
    subgraph ClientLayer["Client-Schicht"]
        FE["React 19 Frontend<br/>(Vite + Tailwind)"]
        SWAGGER["Swagger UI<br/>(OpenAPI Test)"]
    end

    subgraph ApiGateway["API & Sicherheit (.NET 9)"]
        AUTH["JWT Bearer + 2FA Verify"]
        MW["Exception & Logging Middleware"]
        HUB["SignalR Hubs (Chat & Benachrichtigung)"]
        CTRL["REST Controllers"]
    end

    subgraph CoreLayer["Geschäftslogik & Services"]
        SERVICES["Kunde, Ticket, Projekt, Auth Services"]
        VIKA["ViKa AI Engine<br/>(Semantic Kernel 1.x)"]
        PLUGINS["Live SQL Plugins<br/>(Kunde, Ticket, Projekt)<br/>Agent-Plugins<br/>(Kanban, Bericht, Mail/SMS, Termin, Erinnerung)"]
    end

    subgraph DataLayer["Daten & Mandanten-Isolation"]
        EF["AppDbContext<br/>(Global HasQueryFilter via MandantId)"]
        MSSQL[("SQL Server 2022")]
        REDIS[("Redis 7 Cache<br/>(2FA & Session)")]
        QDRANT[("Qdrant Vector DB<br/>(RAG Wissensbasis)")]
        OLLAMA["Ollama LLM<br/>(qwen2.5:7b + nomic-embed-text)"]
    end

    FE -->|REST / HTTPS| AUTH
    SWAGGER -->|REST / HTTPS| AUTH
    AUTH --> MW --> CTRL
    FE -->|WebSockets| HUB
    CTRL --> SERVICES
    CTRL --> VIKA
    VIKA --> PLUGINS
    SERVICES --> EF
    PLUGINS --> EF
    EF --> MSSQL
    SERVICES --> REDIS
    VIKA --> QDRANT
    VIKA --> OLLAMA
```

---

### 📂 Projektstruktur (Clean Architecture)

```text
Vista.Core/
├── Controllers/              # REST Endpunkte (Kunde, Ticket, Auth, Chat, VikaAdmin etc.)
├── Services/                 # Geschäftslogik
│   ├── ChatBot/              # ViKa AI Assistent, RAG Suche, Input/Output Filter
│   ├── JwtService.cs         # Token-Generierung & Refresh Token Rotation
│   ├── ZweiFaktorService.cs  # Redis-basiertes 2FA OTP Management
│   ├── FileStorageService.cs # Sicherer Dateiupload mit Path-Traversal-Schutz
│   └── EmailService.cs       # Vorlagenbasierter E-Mail- & 2FA-Service
├── Data/                     # Datenzugriffsschicht
│   ├── AppDbContext.cs       # EF Core DbContext & Strikter Mandanten-Query-Filter
│   └── DataSeeder.cs         # Automatische Initialisierung von Admin & Demo-Daten
├── Models/                   # Entitäten (Basis- & Mandantenmodelle)
├── Plugins/                  # Semantic Kernel Plugins (SQL-Abfragen + ViKa-Agent-Aktionen)
├── Hubs/                     # SignalR Hubs (ChatHub, VikaChatBotHub, BenachrichtigungHub)
├── DTOs/                     # Request- & Response-Objekte
├── Validators/               # FluentValidation Validierungsregeln
├── Options/                  # ViKa-Konfiguration (Modell, RAG, Limits)
└── Program.cs                # DI-Container, Middleware Pipeline & Konfiguration
```

---

### 🛡️ Mandantenisolierung auf AppDbContext-Ebene

Die Datensicherheit wird nicht durch fehleranfällige manuelle Controller-Prüfungen geregelt, sondern direkt im ORM (`AppDbContext`):

```csharp
// AppDbContext.cs
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                 .Where(t => typeof(MandantEntity).IsAssignableFrom(t.ClrType)))
    {
        modelBuilder.Entity(entityType.ClrType).HasQueryFilter(
            e => _currentMandantId != null && EF.Property<Guid>(e, "MandantId") == _currentMandantId);
    }
}
```
* **Garantie:** Bei jeder Datenbankabfrage (`_db.Kunden.ToListAsync()`) fügt EF Core automatisch `WHERE MandantId = '...'` ein.
* Ohne gültigen MandantId-Claim liefert das System **0 Datensätze** zurück; Datenlecks sind ausgeschlossen.

---

### 🔄 Ablaufbeispiel: Kundenerstellung (Customer Creation Flow)

```text
[1. Client-Anfrage]
  POST /api/Kunde  |  Header: Authorization: Bearer <JWT_TOKEN>
  Body: { "unternehmen": "TechBank AG", "email": "info@techbank.de" }
          │
          ▼
[2. Auth-Middleware]
  JWT wird validiert ➔ "MandantId"-Claim wird aus dem Token extrahiert.
          │
          ▼
[3. FluentValidation]
  KundeRequestDtoValidator prüft Format & Pflichtfelder.
          │
          ▼
[4. Controller]
  MandantId wird zugewiesen: kunde.MandantId = mandantId.Value;
          │
          ▼
[5. AppDbContext]
  Entität wird in Microsoft SQL Server gespeichert.
          │
          ▼
[6. Künftige Leseabfragen]
  Global Query Filter garantiert, dass nur dieser Mandant die Daten abrufen kann.
```

---

### 🚀 Schnellstart (Docker)

```bash
git clone https://github.com/Goekss/Vista.Core.git
cd Vista.Core
cp .env.example .env
docker compose up -d --build
docker exec -it vistacore-ollama ollama pull qwen2.5:7b
docker exec -it vistacore-ollama ollama pull nomic-embed-text
```

* **Swagger UI:** `http://localhost:8080/swagger`
* **Standard-Zugangsdaten:** E-Mail: `admin@vista.local` | Passwort: `Test123!` | Rolle: `SuperAdmin`

---

### ☁️ Deployment (Azure VM)

1. **Voraussetzung:** Eine Azure Ubuntu-VM mit installiertem Docker.
2. **GitHub Secrets** hinterlegen: `AZURE_VM_HOST`, `AZURE_VM_USER`, `AZURE_VM_SSH_KEY`, `GHCR_PAT`.
3. **Einmalig auf der VM:**
   ```bash
   sudo mkdir -p /opt/vista
   sudo nano /opt/vista/.env   # JWT_KEY, MSSQL_SA_PASSWORD, SMTP_*, CONNECTION_STRINGS__DEFAULT, FRONTEND_ORIGIN
   ```
4. **Deploy:** Push auf `main` oder manuell über „Run workflow" (Actions).
   - Standard: API + MSSQL + Redis → `docker compose -f docker-compose.azure.yml up -d`
   - Mit KI (Ollama + Qdrant) → `docker compose -f docker-compose.azure.yml --profile ai up -d`
   - Modelle einmalig laden → `docker compose -f docker-compose.azure.yml --profile ai exec ollama ollama pull qwen2.5:7b && docker compose -f docker-compose.azure.yml --profile ai exec ollama ollama pull nomic-embed-text`

*Workflow:* [`.github/workflows/azure-ghactions.yml`](.github/workflows/azure-ghactions.yml) · *Compose:* [`docker-compose.azure.yml`](docker-compose.azure.yml)

---

### 🧪 87 Tests (xUnit: Controller, Sicherheit & ViKa)

```bash
dotnet test Vista.Tests/Vista.Tests.csproj
```
* ✅ **Mandanten-Isolation:** Listenabfragen, fremde IDs (`404`) sowie `PUT`/`DELETE` auf fremde Entitäten sind blockiert.
* ✅ **Anonyme Abfragen:** ohne `MandantId`-Claim werden 0 Datensätze geliefert.
* ✅ **Eigentümerschaft:** Fremde Kunden-/Projekt-/Benutzer-Referenzen werden bei Schreibzugriffen mit `403` abgewiesen.
* ✅ **2FA & JWT:** Code-Validierung und Token-Erzeugung.
* ✅ **Rollen-Attribute:** Admin/SuperAdmin-Schutz auf sensiblen Controllern (ein NurLesen-Schreibschutz ist noch nicht aktiv).
* ✅ **Eingabevalidierung:** FluentValidation-Regeln für Auth, Kunde, Projekt, Ticket, Ticket-Nachricht, Zahlung, Abonnement, Ansprechpartner und Benutzer — ungültige Payloads enden mit `400`.
* ✅ **ViKa:** Modell-/Ollama-Status, Freigabe-Workflow (einmalige Ausführung), Erinnerungs-Worker und Plugin-Gating.

---

### 💻 Technologie-Stack

| Schicht | Technologie |
| :--- | :--- |
| **Backend** | .NET 9 · ASP.NET Core Web API · C# 13 |
| **Datenbank & ORM** | Microsoft SQL Server 2022 · Entity Framework Core 9 |
| **Identität & Sicherheit** | ASP.NET Core Identity · JWT · 2FA (Redis OTP) |
| **Echtzeit** | SignalR (Chat & Benachrichtigungen) |
| **KI-Assistent (RAG)** | Semantic Kernel 1.x · Kernel Memory · Ollama (`qwen2.5:7b`, `nomic-embed-text`) · Qdrant |
| **Validierung & Logging** | FluentValidation · Serilog |
| **Testing & DevOps** | xUnit · Docker Compose · GitHub Actions CI/CD |

> [!NOTE]
> **💳 Zahlungs- und Transaktionsverwaltung (Microservice Roadmap):**  
> Bank-/IBAN-Verwaltung, Checkout-Prozesse, Zahlungsbestätigungen und Transaktions-Tracking sind derzeit vom Core-Backend entkoppelt. Diese Module werden als eigenständiger **Payment-Microservice** mit Fokus auf Skalierbarkeit und PCI-DSS-Konformität realisiert.

---

### 🤖 ViKa Agent (Kanban · Bericht · Mail/SMS · Erinnerung · Termin)

ViKa kann Aktionen **vorschlagen**, führt sie aber erst nach Freigabe aus (Human-in-the-Loop):

| Schritt | Endpoint |
| :--- | :--- |
| Vorschläge anzeigen | `GET /api/VikaAdmin/aktionen?status=Offen` |
| Freigeben (führt aus) | `POST /api/VikaAdmin/aktionen/{id}/bestaetigen` |
| Ablehnen | `POST /api/VikaAdmin/aktionen/{id}/ablehnen` |
| Modell-/Ollama-Status | `GET /api/VikaAdmin/status` |

* **Modellwechsel ohne Code:** `Vika__Model` (Standard `qwen2.5:7b`) + `ollama pull <modell>`.
* **Erinnerungen:** Hintergrunddienst prüft fällige Einträge (`Vika:ErinnerungIntervallSekunden`, Standard 60 s) und sendet E-Mails.
* **SMS:** Standard ist Log-Modus (`LogSmsService`), echter Anbieter über `ISmsService` austauschbar.

---

### 📌 Projekt-Status

Dies ist ein persönliches Projekt zu Demonstrationszwecken. Der Quellcode kann von jedem frei eingesehen, geklont oder heruntergeladen werden.

---

<a id="-türkçe"></a>
## 🇹🇷 Türkçe

**Vista.Core**, küçük ve orta ölçekli işletmeler (KOBİ'ler) için geliştirilmiş, kurumsal veri gizliliğini (GDPR / KVKK) merkeze alan **çok kiracılı (multi-tenant) CRM & SaaS Backend** çözümüdür.  
Müşteri, proje, destek bileti (ticket), gerçek zamanlı iletişim ve abonelik süreçlerini yönetirken; şirket içi verilerini **hiçbir dış bulut sağlayıcısına (OpenAI vb.) sızdırmadan**, tamamen yerel sunucuda çalışan **ViKa AI (RAG)** asistanı ile güçlendirir.

---

### 🎯 İş Değeri ve Problem Çözümü
Piyasadaki birçok CRM çözümü, müşteri verilerini üçüncü taraf yapay zeka bulutlarına gönderir. Bankacılık, sigortacılık, sağlık ve hukuk gibi regülasyona tabi sektörlerde bu durum kritik bir veri güvenliği ve uyumluluk ihlalidir.

**Vista.Core, bu problemi iki temel mimari kural ile çözer:**
1. **Mutlak Kiracı İzolasyonu:** Her firmanın verisi veritabanı seviyesinde ayrıştırılır; bir firmanın kullanıcısı diğer firmanın verisine asla erişemez veya değiştiremez.
2. **%100 Yerel Yapay Zeka (ViKa):** Şirket verileri üzerinde semantik arama (RAG) yapan AI modeli, tamamen yerel Ollama ve vektör container'ları üzerinde çalışır.

---

### 🏗️ Mimari Genel Bakış

```mermaid
flowchart TD
    subgraph ClientLayer["İstemci Katmanı"]
        FE["React 19 Frontend<br/>(Vite + Tailwind)"]
        SWAGGER["Swagger UI<br/>(OpenAPI Test)"]
    end

    subgraph ApiGateway["API & Güvenlik (.NET 9)"]
        AUTH["JWT Bearer + 2FA Doğrulama"]
        MW["Hata & Loglama Middleware"]
        HUB["SignalR Hub'ları (Chat & Bildirim)"]
        CTRL["REST Controller'lar"]
    end

    subgraph CoreLayer["İş Mantığı & Servisler"]
        SERVICES["Müşteri, Destek, Proje, Kimlik Servisleri"]
        VIKA["ViKa AI Motoru<br/>(Semantic Kernel 1.x)"]
        PLUGINS["Canlı SQL Eklentileri<br/>(Kunde, Ticket, Projekt)<br/>Ajan Eklentileri<br/>(Kanban, Rapor, Mail/SMS, Toplantı, Hatırlatma)"]
    end

    subgraph DataLayer["Veri & Kiracı İzolasyonu"]
        EF["AppDbContext<br/>(MandantId ile Global HasQueryFilter)"]
        MSSQL[("SQL Server 2022")]
        REDIS[("Redis 7 Cache<br/>(2FA & Oturum)")]
        QDRANT[("Qdrant Vektör DB<br/>(RAG Bilgi Bankası)")]
        OLLAMA["Ollama LLM<br/>(qwen2.5:7b + nomic-embed-text)"]
    end

    FE -->|REST / HTTPS| AUTH
    SWAGGER -->|REST / HTTPS| AUTH
    AUTH --> MW --> CTRL
    FE -->|WebSockets| HUB
    CTRL --> SERVICES
    CTRL --> VIKA
    VIKA --> PLUGINS
    SERVICES --> EF
    PLUGINS --> EF
    EF --> MSSQL
    SERVICES --> REDIS
    VIKA --> QDRANT
    VIKA --> OLLAMA
```

---

### 📂 Proje Dizin Yapısı (Clean Architecture)

```text
Vista.Core/
├── Controllers/              # REST API Endpoint'leri (Kunde, Ticket, Auth, Chat, VikaAdmin vb.)
├── Services/                 # İş Mantığı Servisleri
│   ├── ChatBot/              # ViKa AI Asistanı, RAG Arama, Chat Giriş/Çıkış Filtreleri
│   ├── JwtService.cs         # Token üretimi ve Refresh Token rotasyonu
│   ├── ZweiFaktorService.cs  # Redis destekli 2FA OTP yönetimi
│   ├── FileStorageService.cs # Güvenli dosya yükleme (Path traversal korumalı)
│   └── EmailService.cs       # Şablonlu bildirim & 2FA e-posta servisi
├── Data/                     # Veri Erişim Katmanı
│   ├── AppDbContext.cs       # EF Core DbContext & Global Çok Kiracılı Query Filter
│   └── DataSeeder.cs         # Varsayılan admin, demo kiracı ve örnek veri tohumlama
├── Models/                   # Entity Modelleri (Temel ve Kiracı Modelleri)
├── Plugins/                  # Semantic Kernel Eklentileri (SQL sorguları + ViKa ajan aksiyonları)
├── Hubs/                     # Gerçek zamanlı SignalR Hub'ları (ChatHub, VikaChatBotHub, BenachrichtigungHub)
├── DTOs/                     # İstek ve yanıt veri transfer nesneleri (Request/Response DTOs)
├── Validators/               # FluentValidation kural sınıfları
├── Options/                  # ViKa yapılandırması (model, RAG, limitler)
└── Program.cs                # DI Container, Middleware Pipeline ve Konfigürasyon
```

---

### 🛡️ AppDbContext Seviyesinde Kiracı İzolasyonu

Vista.Core'da kiracı güvenliği **asla controller seviyesindeki manuel `if` kontrollerine bırakılmaz**. Güvenlik, doğrudan ORM (`AppDbContext`) seviyesinde garanti edilir:

```csharp
// AppDbContext.cs
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                 .Where(t => typeof(MandantEntity).IsAssignableFrom(t.ClrType)))
    {
        modelBuilder.Entity(entityType.ClrType).HasQueryFilter(
            e => _currentMandantId != null && EF.Property<Guid>(e, "MandantId") == _currentMandantId);
    }
}
```
* **Garanti:** Kullanıcı bir SQL sorgusu attığında (`_db.Kunden.ToListAsync()`), EF Core arka planda otomatik olarak `WHERE MandantId = '...'` filtresini enjekte eder.
* Token taşımayan veya MandantId claim'i bulunmayan bir istek atılırsa, sistem matematiksel olarak **0 kayıt** döner; kiracılar arası veri sızıntısı engellenir.

---

### 🔄 Müşteri Oluşturma Akışı (Customer Creation Flow)

```text
[1. İstemci İsteği]
  POST /api/Kunde  |  Header: Authorization: Bearer <JWT_TOKEN>
  Body: { "unternehmen": "TechBank AG", "email": "info@techbank.de" }
          │
          ▼
[2. Kimlik Doğrulama Middleware]
  JWT çözülür ➔ ClaimsPrincipal içerisinden "MandantId" çıkarılır.
          │
          ▼
[3. FluentValidation]
  KundeRequestDtoValidator çalışır (Format ve zorunlu alanlar denetlenir).
          │
          ▼
[4. Controller]
  Aktif kullanıcının MandantId'si atanır: kunde.MandantId = mandantId.Value;
          │
          ▼
[5. AppDbContext]
  Kayıt Microsoft SQL Server veritabanına yazılır.
          │
          ▼
[6. Sonraki Okuma İstekleri]
  Global Query Filter sayesinde sadece ilgili kiracı bu kaydı okuyabilir.
```

---

### 🚀 Hızlı Başlangıç (Docker)

```bash
git clone https://github.com/Goekss/Vista.Core.git
cd Vista.Core
cp .env.example .env
docker compose up -d --build
docker exec -it vistacore-ollama ollama pull qwen2.5:7b
docker exec -it vistacore-ollama ollama pull nomic-embed-text
```

* **Swagger API UI:** `http://localhost:8080/swagger`
* **Varsayılan Test Hesabı:** E-posta: `admin@vista.local` | Şifre: `Test123!` | Rol: `SuperAdmin`

---

### ☁️ Dağıtım / Deployment (Azure VM)

1. **Ön koşul:** Docker kurulu bir Azure Ubuntu VM.
2. **GitHub Secrets** ekle: `AZURE_VM_HOST`, `AZURE_VM_USER`, `AZURE_VM_SSH_KEY`, `GHCR_PAT`.
3. **VM'de bir kez:**
   ```bash
   sudo mkdir -p /opt/vista
   sudo nano /opt/vista/.env   # JWT_KEY, MSSQL_SA_PASSWORD, SMTP_*, CONNECTION_STRINGS__DEFAULT, FRONTEND_ORIGIN
   ```
4. **Deploy:** `main`'e push et veya Actions'ta "Run workflow" ile tetikle.
   - Varsayılan: API + MSSQL + Redis → `docker compose -f docker-compose.azure.yml up -d`
   - AI dahil (Ollama + Qdrant) → `docker compose -f docker-compose.azure.yml --profile ai up -d`
   - Modelleri bir kez indir → `docker compose -f docker-compose.azure.yml --profile ai exec ollama ollama pull qwen2.5:7b && docker compose -f docker-compose.azure.yml --profile ai exec ollama ollama pull nomic-embed-text`

*Workflow:* [`.github/workflows/azure-ghactions.yml`](.github/workflows/azure-ghactions.yml) · *Compose:* [`docker-compose.azure.yml`](docker-compose.azure.yml)

---

### 🧪 87 Test (xUnit: Controller, Güvenlik ve ViKa)

```bash
dotnet test Vista.Tests/Vista.Tests.csproj
```
* ✅ **Kiracı izolasyonu:** Liste sorguları, yabancı ID'ler (`404`) ve yabancı kayıtlarda `PUT`/`DELETE` engeli.
* ✅ **Anonim sorgular:** `MandantId` claim'i yoksa 0 kayıt döner.
* ✅ **Sahiplik:** Yabancı müşteri/proje/kullanıcı referansları yazma işlemlerinde `403` ile reddedilir.
* ✅ **2FA & JWT:** Kod doğrulama ve token üretimi.
* ✅ **Rol nitelikleri:** Hassas controller'larda Admin/SuperAdmin koruması (NurLesen yazma kısıtı henüz aktif değil).
* ✅ **Girdi doğrulama:** Auth, Kunde, Projekt, Ticket, Ticket-Nachricht, Zahlung, Abonnement, Ansprechpartner ve Benutzer için FluentValidation kuralları — geçersiz payload'lar `400` döner.
* ✅ **ViKa:** Model/Ollama durumu, onay akışı (tek seferlik çalıştırma), hatırlatma worker'ı ve plugin gating.

---

### 💻 Teknoloji Yığını (Tech Stack)

| Katman | Teknoloji |
| :--- | :--- |
| **Backend** | .NET 9 · ASP.NET Core Web API · C# 13 |
| **Veritabanı & ORM** | Microsoft SQL Server 2022 · Entity Framework Core 9 |
| **Kimlik & Güvenlik** | ASP.NET Core Identity · JWT · 2FA (Redis OTP) |
| **Gerçek Zamanlı** | SignalR (Chat & Bildirimler) |
| **Yapay Zeka (AI/RAG)** | Semantic Kernel 1.x · Kernel Memory · Ollama (`qwen2.5:7b`, `nomic-embed-text`) · Qdrant |
| **Doğrulama & Günlük** | FluentValidation · Serilog |
| **Test & DevOps** | xUnit · Docker Compose · GitHub Actions CI/CD |

> [!NOTE]
> **💳 Ödeme ve İşlem Yönetimi (Payment Microservice):**  
> Banka/IBAN yönetimi, ödeme başlatma (checkout), işlem onayı ve dekont/transaksiyon takibi gibi finansal işlevler mevcut çekirdek API'ye dahil edilmemiştir. Bu yapı, yüksek güvenlik ve PCI-DSS uyumluluğu gözetilerek bağımsız bir **Ödeme ve Finans Mikroservisi (Payment Microservice)** olarak geliştirilip sisteme entegre edilecektir.

---

### 🤖 ViKa Ajanı (Kanban · Rapor · Mail/SMS · Hatırlatma · Toplantı)

ViKa aksiyonları **önerir**, ancak yalnızca onaydan sonra çalıştırır (insan kontrolü):

| Adım | Endpoint |
| :--- | :--- |
| Önerileri listele | `GET /api/VikaAdmin/aktionen?status=Offen` |
| Onayla (çalıştırır) | `POST /api/VikaAdmin/aktionen/{id}/bestaetigen` |
| Reddet | `POST /api/VikaAdmin/aktionen/{id}/ablehnen` |
| Model/Ollama durumu | `GET /api/VikaAdmin/status` |

* **Kodsuz model değişimi:** `Vika__Model` (varsayılan `qwen2.5:7b`) + `ollama pull <model>`.
* **Hatırlatmalar:** Arka plan servisi zamanı gelenleri kontrol eder (`Vika:ErinnerungIntervallSekunden`, varsayılan 60 sn) ve e-posta gönderir.
* **SMS:** Varsayılan log modu (`LogSmsService`); gerçek sağlayıcı `ISmsService` ile değiştirilebilir.

---

### 📌 Proje Durumu

Bu çalışma kişisel bir vitrin ve geliştirme projesidir; lisans kısıtlaması bulunmamaktadır, dileyen herkes projeyi inceleyebilir veya indirebilir.

---

<a id="-english"></a>
## 🇬🇧 English

**Vista.Core** is an enterprise-grade multi-tenant **CRM and SaaS backend** engineered for small and medium-sized enterprises (SMEs) running on **.NET 9 Web API**. It manages customers, projects, support tickets, real-time messaging, and subscription workflows.  
Its hallmark feature is **ViKa**, a GDPR-compliant, **fully offline AI assistant (RAG)** that never sends confidential business data to external cloud providers (such as OpenAI).

---

### 🎯 Business Value & Core Objective
Standard SaaS CRMs often stream confidential records to third-party AI clouds. In regulated industries (banking, insurance, healthcare, legal), this represents a critical security and compliance violation.

**Vista.Core eliminates this risk with two core architectural pillars:**
1. **Strict Tenant Isolation:** Data isolation is enforced at the database layer; Tenant A can never view or modify Tenant B's data.
2. **100% On-Premise AI (ViKa):** RAG (Retrieval-Augmented Generation) queries execute locally against self-hosted Ollama and vector containers.

---

### 🏗️ Architecture Overview

```mermaid
flowchart TD
    subgraph ClientLayer["Client Layer"]
        FE["React 19 Frontend<br/>(Vite + Tailwind)"]
        SWAGGER["Swagger UI<br/>(OpenAPI Test)"]
    end

    subgraph ApiGateway["API & Security (.NET 9)"]
        AUTH["JWT Bearer + 2FA Verify"]
        MW["Exception & Logging Middleware"]
        HUB["SignalR Hubs (Chat & Notifications)"]
        CTRL["REST Controllers"]
    end

    subgraph CoreLayer["Business Logic & Services"]
        SERVICES["Customer, Ticket, Project, Auth Services"]
        VIKA["ViKa AI Engine<br/>(Semantic Kernel 1.x)"]
        PLUGINS["Live SQL Plugins<br/>(Kunde, Ticket, Projekt)<br/>Agent Plugins<br/>(Kanban, Report, Mail/SMS, Meeting, Reminder)"]
    end

    subgraph DataLayer["Data & Tenant Isolation"]
        EF["AppDbContext<br/>(Global HasQueryFilter via MandantId)"]
        MSSQL[("SQL Server 2022")]
        REDIS[("Redis 7 Cache<br/>(2FA & Session)")]
        QDRANT[("Qdrant Vector DB<br/>(RAG Knowledge Base)")]
        OLLAMA["Ollama LLM<br/>(qwen2.5:7b + nomic-embed-text)"]
    end

    FE -->|REST / HTTPS| AUTH
    SWAGGER -->|REST / HTTPS| AUTH
    AUTH --> MW --> CTRL
    FE -->|WebSockets| HUB
    CTRL --> SERVICES
    CTRL --> VIKA
    VIKA --> PLUGINS
    SERVICES --> EF
    PLUGINS --> EF
    EF --> MSSQL
    SERVICES --> REDIS
    VIKA --> QDRANT
    VIKA --> OLLAMA
```

---

### 📂 Clean Architecture Project Structure

```text
Vista.Core/
├── Controllers/              # REST Endpoints (Customer, Ticket, Auth, Chat, VikaAdmin etc.)
├── Services/                 # Core Business Services
│   ├── ChatBot/              # ViKa AI Assistant, RAG Engine, Input/Output Filters
│   ├── JwtService.cs         # JWT Generation & Refresh Token Rotation
│   ├── ZweiFaktorService.cs  # Redis-backed 2FA OTP Service
│   ├── FileStorageService.cs # Path-traversal-safe file upload engine
│   └── EmailService.cs       # Templated notification & 2FA email service
├── Data/                     # Data Access Layer
│   ├── AppDbContext.cs       # EF Core DbContext & Global Multi-Tenant Query Filter
│   └── DataSeeder.cs         # Automated seed of Admin, Demo Tenant & Sample Data
├── Models/                   # Domain Entities (Base & Tenant Entities)
├── Plugins/                  # Semantic Kernel Plugins (SQL queries + ViKa agent actions)
├── Hubs/                     # SignalR Real-Time Hubs (ChatHub, VikaChatBotHub, NotificationHub)
├── DTOs/                     # Request & Response Data Transfer Objects
├── Validators/               # FluentValidation Rules
├── Options/                  # ViKa configuration (model, RAG, limits)
└── Program.cs                # DI Container, Middleware Pipeline & Configuration
```

---

### 🛡️ AppDbContext-Level Tenant Isolation

Data isolation is never delegated to fragile manual `if` checks in controllers. It is enforced globally in the ORM (`AppDbContext`):

```csharp
// AppDbContext.cs
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                 .Where(t => typeof(MandantEntity).IsAssignableFrom(t.ClrType)))
    {
        modelBuilder.Entity(entityType.ClrType).HasQueryFilter(
            e => _currentMandantId != null && EF.Property<Guid>(e, "MandantId") == _currentMandantId);
    }
}
```
* **Guarantee:** Every LINQ query (`_db.Kunden.ToListAsync()`) automatically executes with `WHERE MandantId = '...'`.
* Unauthenticated requests or missing claims return **0 records**, mathematically preventing cross-tenant data leaks.

---

### 🔄 Customer Creation Flow

```text
[1. Client Request]
  POST /api/Kunde  |  Header: Authorization: Bearer <JWT_TOKEN>
  Body: { "unternehmen": "TechBank AG", "email": "info@techbank.de" }
          │
          ▼
[2. Authentication Middleware]
  JWT is decoded ➔ "MandantId" claim is extracted from user identity.
          │
          ▼
[3. FluentValidation]
  KundeRequestDtoValidator validates required fields and formats.
          │
          ▼
[4. Controller]
  MandantId is assigned: kunde.MandantId = mandantId.Value;
          │
          ▼
[5. AppDbContext]
  Entity is saved to Microsoft SQL Server.
          │
          ▼
[6. Subsequent Queries]
  Global Query Filter ensures only the creator tenant can read the customer.
```

---

### 🚀 Quick Start (Docker)

```bash
git clone https://github.com/Goekss/Vista.Core.git
cd Vista.Core
cp .env.example .env
docker compose up -d --build
docker exec -it vistacore-ollama ollama pull qwen2.5:7b
docker exec -it vistacore-ollama ollama pull nomic-embed-text
```

* **Swagger UI:** `http://localhost:8080/swagger`
* **Default Credentials:** Email: `admin@vista.local` | Password: `Test123!` | Role: `SuperAdmin`

---

### ☁️ Deployment (Azure VM)

1. **Prerequisite:** An Azure Ubuntu VM with Docker installed.
2. **Add GitHub Secrets:** `AZURE_VM_HOST`, `AZURE_VM_USER`, `AZURE_VM_SSH_KEY`, `GHCR_PAT`.
3. **One-time VM setup:**
   ```bash
   sudo mkdir -p /opt/vista
   sudo nano /opt/vista/.env   # JWT_KEY, MSSQL_SA_PASSWORD, SMTP_*, CONNECTION_STRINGS__DEFAULT, FRONTEND_ORIGIN
   ```
4. **Deploy:** Push to `main` or trigger manually via "Run workflow" (Actions).
   - Default: API + MSSQL + Redis → `docker compose -f docker-compose.azure.yml up -d`
   - Include AI (Ollama + Qdrant) → `docker compose -f docker-compose.azure.yml --profile ai up -d`
   - Pull the models once → `docker compose -f docker-compose.azure.yml --profile ai exec ollama ollama pull qwen2.5:7b && docker compose -f docker-compose.azure.yml --profile ai exec ollama ollama pull nomic-embed-text`

*Workflow:* [`.github/workflows/azure-ghactions.yml`](.github/workflows/azure-ghactions.yml) · *Compose:* [`docker-compose.azure.yml`](docker-compose.azure.yml)

---

### 🧪 87 Tests (xUnit: Controllers, Security & ViKa)

```bash
dotnet test Vista.Tests/Vista.Tests.csproj
```
* ✅ **Tenant isolation:** list queries, foreign IDs (`404`) and `PUT`/`DELETE` on foreign entities are blocked.
* ✅ **Anonymous queries:** without a `MandantId` claim, 0 records are returned.
* ✅ **Ownership:** foreign customer/project/user references are rejected with `403` on writes.
* ✅ **2FA & JWT:** code validation and token generation.
* ✅ **Role attributes:** Admin/SuperAdmin protection on sensitive controllers (a NurLesen write lock is not active yet).
* ✅ **Input validation:** FluentValidation rules for auth, customer, project, ticket, ticket message, payment, subscription, contact and user payloads — invalid bodies return `400`.
* ✅ **ViKa:** model/Ollama status, approval workflow (single execution), reminder worker and plugin gating.

---

### 💻 Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | .NET 9 · ASP.NET Core Web API · C# 13 |
| **Database & ORM** | Microsoft SQL Server 2022 · Entity Framework Core 9 |
| **Identity & Security** | ASP.NET Core Identity · JWT · 2FA (Redis OTP) |
| **Real-Time** | SignalR (Chat & Notifications) |
| **AI Assistant (RAG)** | Semantic Kernel 1.x · Kernel Memory · Ollama (`qwen2.5:7b`, `nomic-embed-text`) · Qdrant |
| **Validation & Logging** | FluentValidation · Serilog |
| **Testing & DevOps** | xUnit · Docker Compose · GitHub Actions CI/CD |

> [!NOTE]
> **💳 Payment & Transaction Management (Microservice Roadmap):**  
> Bank/IBAN operations, checkout triggers, payment approvals, and transaction tracking are decoupled from the core API. These capabilities are planned as a dedicated, independent **Payment & Billing Microservice** to ensure high scalability and PCI-DSS compliance.

---

### 🤖 ViKa Agent (Kanban · Report · Mail/SMS · Reminder · Meeting)

ViKa now **proposes** actions and only executes them after approval (human-in-the-loop):

| Step | Endpoint |
| :--- | :--- |
| List proposals | `GET /api/VikaAdmin/aktionen?status=Offen` |
| Approve (executes) | `POST /api/VikaAdmin/aktionen/{id}/bestaetigen` |
| Reject | `POST /api/VikaAdmin/aktionen/{id}/ablehnen` |
| Model / Ollama status | `GET /api/VikaAdmin/status` |

* **Model swap without code:** `Vika__Model` (default `qwen2.5:7b`) + `ollama pull <model>`.
* **Reminders:** A background service processes due reminders (`Vika:ErinnerungIntervallSekunden`, default 60 s) and sends e-mails.
* **SMS:** Default is log mode (`LogSmsService`); a real provider plugs in via `ISmsService`.

---

### 📌 Project Status

This is a personal showcase project. Anyone is free to explore, clone, or download the codebase.
