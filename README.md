# Klinik Kontrol Destek Sistemi (KKDS)

**Diyabet için iki katmanlı erken teşhis ve risk sınıflandırma uygulaması** — .NET 10, Blazor Server, ML.NET.

Doktor hastanın temel ölçümlerini (açlık kan şekeri, sistolik tansiyon, vücut kitle indeksi; isteğe bağlı olarak 5 ileri parametre) girer. Uygulama önce tıp literatüründeki eşik değerleri kontrol eder, ardından ML.NET FastTree modelinden olasılık alır ve ikisini tek bir kararda birleştirir: **Risksiz**, **Sınırda (Prediyabet)** veya **Yüksek Riskli**. Hasta kayıtları SQLite'ta tutulur, tek sayfalık PDF rapor üretilebilir.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Blazor Server](https://img.shields.io/badge/Blazor-Server-512BD4?logo=blazor)
![ML.NET](https://img.shields.io/badge/ML.NET-4.0.2-0078D4)
![SQLite](https://img.shields.io/badge/SQLite-EF%20Core%2010-003B57?logo=sqlite)
![Tests](https://img.shields.io/badge/xUnit-35%20test-success)

![Gösterge paneli](docs/screenshots/02-dashboard.png)

## Ekran görüntüleri

| Hibrit risk tahmini | Hasta detayı |
|---|---|
| ![Tahmin sonucu](docs/screenshots/05-predict.png) | ![Hasta detayı](docs/screenshots/04-patient-detail.png) |
| **Hasta listesi** | **Doktor girişi** |
| ![Hastalar](docs/screenshots/03-patients.png) | ![Giriş](docs/screenshots/00-login.png) |

Tahmin ekranındaki örnekte model ham olarak %1 risk veriyor; tansiyon 140 mmHg eşiğini aştığı için hibrit olasılık %35'e yükseltiliyor ve hasta **Sınırda** grubuna düşüyor. Ekrandaki hasta verileri tamamen uydurmadır.

<details>
<summary>Anasayfa</summary>

![Anasayfa](docs/screenshots/01-home.png)

</details>

## Özellikler

- ASP.NET Core Identity ile cookie tabanlı doktor girişi
- Hasta CRUD, hasta detayında son 5 ölçüm ve tahmin geçmişi
- 3 birincil parametreyle hızlı tahmin; 5 ileri parametre (Pregnancies, SkinThickness, Insulin, DiabetesPedigreeFunction, Age) boş bırakılırsa Pima medyanı kullanılır
- Ham ML olasılığı ile hibrit olasılık yan yana, aşılan tıbbi eşikler ayrı bayrak olarak listelenir
- Gösterge paneli: toplam hasta/tahmin, son 7 gün, risk dağılımı (donut), son tahminler
- QuestPDF ile tek sayfalık A4 hasta raporu

## Mimari

```mermaid
flowchart LR
    subgraph Web["DiabetesEarlyDetection.Web (Blazor Server)"]
        UI["Razor sayfaları<br/>Home · Dashboard · Patients · Predict"]
        ID["ASP.NET Core Identity"]
        PDF["/patients/{id}/report<br/>PDF endpoint"]
    end

    subgraph Core["DiabetesEarlyDetection.Core"]
        PS["PredictionService"]
        TRC["ThresholdRiskChecker"]
        HRC["HybridRiskCalculator"]
        MT["ModelTrainer<br/>(FastTree, 200 ağaç)"]
        RS["ReportService<br/>(QuestPDF)"]
    end

    subgraph Infra["DiabetesEarlyDetection.Infrastructure"]
        DB["ApplicationDbContext<br/>EF Core 10"]
    end

    CSV[("ml/data/diabetes.csv<br/>Pima dataset")]
    MODEL[("ml/models/<br/>diabetes-model.zip")]
    SQLITE[("SQLite<br/>app.db")]

    UI --> PS
    UI --> DB
    PDF --> RS
    PDF --> DB
    ID --> DB
    PS --> TRC
    PS --> HRC
    PS --> MODEL
    CSV --> MT --> MODEL
    DB --> SQLITE
```

Referans yönü: `Web → Core + Infrastructure`, `Infrastructure → Core`, `Tests → Core + Infrastructure`. Core katmanı ML.NET ve QuestPDF dışında dış pakete bağımlı değil. Mimari kararların gerekçeleri [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), arayüz tasarım sistemi [docs/DESIGN-SYSTEM.md](docs/DESIGN-SYSTEM.md) içinde.

## Hibrit karar mekanizması

```mermaid
flowchart TD
    A["Ölçüm girişi<br/>Glucose · BP · BMI (+5 ileri parametre)"] --> B["1. Eşik kontrolü"]
    A --> C["2. ML.NET FastTree<br/>ham olasılık p"]
    B --> B1{"Glucose > 126<br/>BP ≥ 140<br/>BMI ≥ 30"}
    B1 --> D["Aşılan eşik sayısı n"]
    C --> E["3. Boost<br/>final = max(p, alt sınır(n))"]
    D --> E
    E --> F{"final"}
    F -->|"< 0.30"| G["Risksiz"]
    F -->|"0.30 – 0.65"| H["Sınırda (Prediyabet)"]
    F -->|"≥ 0.65"| I["Yüksek Riskli"]
```

| Aşılan eşik | Olasılık alt sınırı |
|---|---|
| 0 | ML olasılığı aynen kullanılır |
| 1 | %35 |
| 2 | %60 |
| 3 | %85 |

Boost uygulandığında arayüzde "tıbbi eşik aşımı nedeniyle yükseltildi" uyarısı gösterilir. Mantık `HybridRiskCalculator` içinde saf statik fonksiyonlar olarak duruyor, birim testleri doğrudan bu sınıfı kullanıyor.

## Model

Pima Indians Diabetes Database (768 satır, 8 öznitelik, ikili etiket, CC0). `Glucose`, `BloodPressure`, `SkinThickness`, `Insulin` ve `BMI` kolonlarındaki sıfırlar eksik veri kabul edilip medyanla dolduruluyor. Verinin %20'si test için ayrılıyor.

| Metrik | Değer |
|---|---|
| Accuracy | 0.79 |
| AUC | 0.83 |
| F1 | 0.68 |
| Precision (pozitif) | 0.74 |
| Recall (pozitif) | 0.63 |

## Teknoloji yığını

| Katman | Tercih |
|---|---|
| Framework | .NET 10 (LTS) |
| UI | Blazor Server, InteractiveServer render mode |
| Makine öğrenmesi | ML.NET 4.0.2, FastTreeBinaryTrainer |
| Veritabanı | SQLite + EF Core 10 (`IDbContextFactory`) |
| Kimlik doğrulama | ASP.NET Core Identity |
| PDF | QuestPDF 2025.12.0 (Community) |
| Test | xUnit 2.9.3, 35 test |

## Kurulum

### Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (en az 10.0.100; `global.json` 10.0.300-preview ile test edildi, `rollForward` açık)
- EF Core aracı: `dotnet tool install --global dotnet-ef --version 10.*`
- HTTPS profili için geliştirici sertifikası: `dotnet dev-certs https --trust` (Windows/macOS)

### Çalıştırma

```powershell
git clone <repo-url>
cd <repo-klasörü>

dotnet restore
dotnet build DiabetesEarlyDetection.slnx

# SQLite veritabanını oluştur (Web projesi altında app.db)
dotnet ef database update `
  --project src/DiabetesEarlyDetection.Infrastructure `
  --startup-project src/DiabetesEarlyDetection.Web

# ML modelini eğit (ml/models/diabetes-model.zip)
dotnet run --project src/DiabetesEarlyDetection.Web -- train

# Testler (model eğitildikten sonra 35/35)
dotnet test DiabetesEarlyDetection.slnx

# Uygulama
dotnet run --project src/DiabetesEarlyDetection.Web --launch-profile https
```

Tarayıcıda `https://localhost:7125` (veya `http` profiliyle `http://localhost:5053`) adresini aç. Veritabanında kullanıcı yok; **Kayıt Ol** ile hesap aç (e-posta onayı kapalı), ardından **Hastalar → + Yeni Hasta** ve **Yeni Tahmin** ile akışı dene.

`train` argümanı verildiğinde `Program.cs` web sunucusunu başlatmaz; yalnızca modeli eğitir, metrikleri ve imputation medyanlarını yazdırıp çıkar.

### Sık karşılaşılan sorunlar

| Belirti | Çözüm |
|---|---|
| `Eğitilmiş model bulunamadı` / entegrasyon testleri kırmızı | Önce `dotnet run --project src/DiabetesEarlyDetection.Web -- train` |
| `dotnet ef` bulunamadı | `dotnet tool install --global dotnet-ef --version 10.*` |
| Tarayıcıda sertifika uyarısı | `dotnet dev-certs https --trust` ya da `http` profili |
| Port 7125 / 5053 dolu | `src/DiabetesEarlyDetection.Web/Properties/launchSettings.json` |
| Migration "table already exists" | Web projesi altındaki `app.db` dosyasını silip migration'ı tekrar çalıştır |
| Build sırasında DLL kilidi | Çalışan `dotnet` sürecini kapat |

## Testler

```powershell
dotnet test
```

- `ThresholdRiskCheckerTests` — tıbbi eşik kuralları
- `HybridRiskCalculatorTests` — boost mantığı ve risk bantları
- `PredictionServiceIntegrationTests` — eğitilmiş modelle uçtan uca tahmin

## Klasör yapısı

```
src/
  DiabetesEarlyDetection.Web/             Blazor Server uygulaması
    Components/Pages/                     Home, Dashboard, Predict, Patients/
    Components/Shared/                    RiskBadge, ThresholdFlagsList, DistributionBar
    Components/Account/                   Identity sayfaları
    Program.cs                            DI, Identity, EF Core, ML servisi, PDF endpoint, train komutu
  DiabetesEarlyDetection.Core/
    Entities/                             Patient, MeasurementRecord, PredictionResult
    Ml/                                   DiabetesInput, DiabetesPrediction, ModelTrainer
    Services/                             PredictionService, ThresholdRiskChecker, HybridRiskCalculator
    Reports/                              PatientReportDocument, ReportService
  DiabetesEarlyDetection.Infrastructure/
    Data/                                 ApplicationDbContext + Migrations/
    Identity/                             ApplicationUser
ml/
  data/diabetes.csv                       Pima veri seti
  models/                                 eğitilmiş model (gitignore)
tests/DiabetesEarlyDetection.Tests/       xUnit testleri
docs/                                     ARCHITECTURE.md, DESIGN-SYSTEM.md, screenshots/
```

## Uyarı

KKDS bir karar destek prototipidir; klinik tanı aracı değildir. Model küçük ve tek kaynaklı (Pima) bir veri setiyle eğitildi.

## Lisans

Üçüncü taraf bileşenler kendi lisanslarına tabidir: ML.NET (MIT), Bootstrap (MIT), QuestPDF (Community License).
