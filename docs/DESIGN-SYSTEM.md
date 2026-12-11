# Tasarım Sistemi (Frontend Design Guide)

Bu doküman KKDS web arayüzünün tasarım sistemini açıklar. Yeni sayfa, yeni bileşen ya da renk düzenlemesi yapacak biri için referans rehberidir. Mevcut Blazor Server projesinin (`src/DiabetesEarlyDetection.Web`) frontend katmanı buradaki kurallara göre yazılmıştır.

## 1. Genel ilkeler

- **Hedef kullanıcı:** klinik karar destek arayüzü kullanan doktor. Hız, okunabilirlik ve veri netliği süslemeden önce gelir.
- **Stil yönü:** klinik editöryel. Soğuk beyaz arka plan, derin lacivert mürekkep, klinik mavi vurgu, sinyal renkleri (yeşil/amber/kırmızı) risk düzeyleri için.
- **Tipografi:** IBM Plex ailesi (Sans + Mono). Görsel bütünlük için Plex Serif yedeği `--font-display` olarak tanımlı ama varsayılan başlıkları Plex Sans 600-700 weight ile çözeriz.
- **Yoğunluk:** orta-yoğun. Beyaz alan generous ama gereksiz dekorasyon yok. Tablolar veri taşıdığı için padding'ler dar tutulmuştur.
- **Animasyon:** sadece yüksek değer üreten etkileşimlerde (sidebar collapse, donut ilk dolum, sayfa fade-in). Mikro-animasyon abartısı yok.
- **Erişilebilirlik:** her interaktif öğe `aria-label` veya `title` taşır. Renk kodlamasına ek olarak ikon veya yazılı etiket bulunur (sadece renge dayanmaz).
- **Tek kaynak:** tüm renkler, fontlar, gölgeler `wwwroot/app.css` içindeki `:root` CSS değişkenlerinde tanımlıdır. Sayfa içinde sabit (hex) renk yazma.

## 2. Renk paleti

`:root` token'ları (tek değişiklik noktası):

| Token | Değer | Kullanım |
|---|---|---|
| `--ink` | `#0d1726` | Birincil metin, sidebar arka planı, koyu butonlar |
| `--ink-soft` | `#1f2b3f` | İkincil koyu yüzeyler |
| `--ink-mute` | `#5a6878` | Yardımcı metin, etiket, meta bilgi |
| `--rule` | `rgba(13,23,38,0.09)` | İnce çizgi, kart kenarı |
| `--rule-2` | `rgba(13,23,38,0.16)` | Vurgu çizgisi, hover kenar |
| `--paper` | `#f3f5f8` | Sayfa arka planı (soğuk klinik beyaz) |
| `--paper-2` | `#ffffff` | Kart, modal, form yüzeyleri |
| `--paper-3` | `#e7ebf1` | Pasif yüzey, tablo başlığı, progress track |
| `--accent` | `#0f6ea3` | Klinik mavi — birincil vurgu, link, marka |
| `--accent-ink` | `#084a6e` | Koyu vurgu, link hover |
| `--signal-low` | `#1f7a4d` | "Risksiz" — yeşil |
| `--signal-mid` | `#b07d12` | "Sınırda" — amber |
| `--signal-high` | `#b32638` | "Yüksek Riskli" — kırmızı |
| `--signal-*-soft` | açık tonlar | Rozet ve uyarı arka planları |

Yeni renk eklerken **token üret, hex tekrar etme**. Sinyal renkleri tıbbi semantiğe sahip — risk göstermek dışında dekoratif kullanılmaz.

## 3. Tipografi

İçe aktarma (Google Fonts, `wwwroot/app.css` tepe satırı):

```
IBM Plex Sans  · 300, 400, 500, 600, 700
IBM Plex Serif · 400, 500, 600 (rezerv, `.is-serif` sınıfı ile)
IBM Plex Mono  · 400, 500, 600
```

Roller:

| Token | Aile | Kullanım |
|---|---|---|
| `--font-sans` | IBM Plex Sans | Tüm gövde, başlık, buton, navigasyon |
| `--font-mono` | IBM Plex Mono | Sayılar (`tnum`), kod, eyebrow etiketler, tarih/zaman |
| `--font-display` | IBM Plex Serif | Yalnızca özel sayfa başlığı için (`.is-serif`). Şu an aktif kullanım yok. |

Hiyerarşi:

- `h1`: 2.0–2.8rem, 600 weight, `-0.025em` tracking. Hero ve sayfa açılışı için.
- `h2`: 1.45–1.75rem, 600 weight. Sayfa başlığı (`page-head` içinde).
- `h3`: 1.15rem, 600 weight. Kart başlığı.
- `h4`: 1.0rem, 600 weight. Bölüm başlığı (`section-head`).
- Gövde: `0.95rem` (`14.5px` base). Line-height `1.55`.
- `eyebrow` sınıfı: Mono, 0.72rem, `0.18em` letter-spacing, uppercase. Bölüm üstüne mini etiket için.
- Sayısal vurgu: `.kpi-mono` sınıfı + `font-feature-settings: 'tnum' 1`.

Süslü serif başlık tercih edilmez — bilimsel proje tonu için sans-serif baskındır.

## 4. Layout sistemi

### 4.1 Kabuk

`Components/Layout/MainLayout.razor` ve `NavMenu.razor` çiftine bağlı bir grid yapı:

```
.page
├── .sidebar-backdrop  (mobil drawer arkası)
├── .sidebar           (280px açık · 76px daraltılmış · drawer mobilde)
└── main
    ├── .app-topbar    (sticky, blur arka)
    └── article.content
```

CSS grid: `grid-template-columns: var(--sidebar-w) 1fr`. `--sidebar-w` 280px (varsayılan), `.is-collapsed` ile 76px.

### 4.2 Etkileşim (collapse + drawer)

**Saf JavaScript**, `wwwroot/layout.js`. Blazor `@rendermode InteractiveServer` kullanılmaz çünkü MainLayout `@Body` parametresi RenderFragment olduğu için interactive rendermode'da serileştirilemiyor.

- Butonlar `data-action` attribute taşır: `toggle-collapse`, `open-drawer`, `close-drawer`.
- JS tek `click` listener ile `.page` üzerine `is-collapsed` / `is-drawer-open` sınıflarını ekler/çıkarır.
- Daraltma tercihi `localStorage.kkds.sidebar.collapsed` anahtarında kalıcı.
- Mobil eşiği: `max-width: 960px`. Bu eşiğin altında collapse rail davranışı kapanır, drawer modu devreye girer.
- Escape tuşu drawer'ı kapatır. Mobil link tıklamalarında drawer otomatik kapanır.

Sidebar üzerinde yeni bir etkileşim eklenecekse `layout.js`'in `onClick` switch'ine yeni `data-action` eklenir; Blazor tarafına state taşınmaz.

### 4.3 Topbar

- Sticky, `backdrop-filter: blur(14px)`.
- Sol: burger (mobil), collapse (desktop), breadcrumb (KKDS / sayfa adı).
- Sağ: geliştirici etiketi (`.topbar-author`), sistem durum noktası (`.status-dot` — yeşil pulse).
- Breadcrumb etiketi `MainLayout.razor` içindeki `UpdateLabel` switch'inden gelir. Yeni route eklenince bu switch güncellenir.

### 4.4 Sidebar

- Marka: `KKDS.` (açık) ↔ `K.` (daraltılmış).
- İkon: 18×18 inline SVG, stroke 1.6. Bootstrap icon font kullanılmaz.
- Aktif item: teal/mavi gradient arka, sol kenarında 6×6 nokta.
- Daraltılmış halde label, eyebrow ve footer gizli; hover'da native `title` tooltip.
- Footer'da geliştirici etiketi + model bilgisi (`FastTree · AUC 0.83`).
- Daraltılmış footer: baş harfli daire.

## 5. Bileşen sistemi

### 5.1 Kart (`.card`)

- Saf beyaz arka, `--rule` ince kenar, `var(--rad-lg)` 18px köşe, `--shadow-soft`.
- `.card-header`: arka plan yok, dipte ince çizgi, eyebrow tarzı uppercase başlık + sağ tarafta eyebrow tag.
- `.card-body`: 1.4rem padding.
- Stat kart (`.stat-card`): üstte 3px renkli accent şerit — varyantlar `.is-warn`, `.is-risk`, `.is-quiet`. İçinde uppercase label + büyük sayı + alt açıklama.

### 5.2 Buton

- `border-radius: 999px` (pill), `font-weight: 500`, `letter-spacing: -0.005em`.
- Varyantlar: `.btn-primary` (koyu mürekkep), `.btn-outline-primary/secondary/success/danger` (sadece kenarlık), `.btn-lg`, `.btn-sm`, `.btn-link`.
- Hover'da `transform: translateY(0)` (sadece active state'te 1px iniş). Çok hareketli buton istemiyoruz.
- Focus halkası `0 0 0 4px rgba(15,110,163,0.18)` — klinik mavi.

Yeni buton tipi gerekirse pill kuralını koru, sadece renk + kenar varyasyonu üret.

### 5.3 Form

- Label: mono, 0.7rem, uppercase, `0.16em` letter-spacing — bir "field caption" görünümü. Üstte ayrı satır.
- Input: 1px `--rule-2` kenar, `var(--rad-md)` köşe, mono font (sayı/tarih için tabular hizalama).
- Focus: kenar `--ink`, dışa 4px hafif mavi halka, arka plan saf beyaz.
- Validation message kırmızı, küçük punto, 0.3rem margin-top.

`DataAnnotations` ile validation kullanılır — `FluentValidation` projeye girmedi.

### 5.4 Rozet (`RiskBadge`)

- `<span class="badge bg-success|bg-warning|bg-danger">RİSK SEVİYESİ</span>`.
- Solunda 6×6 dot, mono caps yazı, ince kenarlık + yumuşak arka plan.
- `RiskBadge.razor` `RiskLevel` enum'u alır, `DisplayAttribute` ile Türkçe etikete dönüştürür.

Risk seviyesini bir yerde gösteriyorsan bu bileşeni kullan, manuel renk uydurma.

### 5.5 Tablo

- `--paper-2` arka, dış kenarda ince çizgi + `var(--shadow-soft)`.
- Başlık: mono caps, paper-3 arka. Hücreler 0.9rem padding.
- Sayı kolonu için `<th class="num">` ya da `<td class="num">` — mono font otomatik.
- Hover satır: hafif mavi tint.

`.table-responsive` sarmalayıcı tabloyu kart görünümlü kapsül içine alır.

### 5.6 Uyarı (`.alert`)

- Sol kenarda 4px renkli stripe + soft arka plan.
- Varyantlar: `info`, `warning`, `success`, `danger`, `light`.
- İçinde `<div>...</div>` ile metin sarın — `::before` stripe çizgisi flex item olarak hizalanır.

### 5.7 Risk Donut + Legend

`Components/Shared/RiskDonut.razor` ile `LegendRow.razor`. Gösterge panelinde tek kullanım var.

- SVG donut: r=78, stroke-width=26, viewBox 200×200.
- Üç segment stroke-dasharray tekniğiyle (`-90deg` rotate, çevre = `2πr`).
- Merkezde toplam sayı + MONO altyazı.
- Yan tarafında üç legend satırı: swatch · etiket · `count/total` · yüzde. Yüzde renk segmenti ile eşleşir.

`DistributionBar.razor` bileşeni hâlâ projede ama gösterge panelinde donut tercih edildi. Başka bir veri görselleştirme yeri açılırsa donut + legend kombosu kullanılabilir; tek seferlik çubuk gerekirse `DistributionBar` yedek olarak orada.

### 5.8 Risk Meter (Predict ekranı)

Predict sayfasında tahmin sonucu için özel kompozisyon:

```
[ML Modeli (ham %) ]  →  [Hibrit Risk %  + RiskBadge]  [Risk Bantları]
```

- Sol: gri büyük rakam (ML ham olasılığı).
- Orta: jumbo rakam (hibrit), altında rozet ve "tıbbi eşik yükseltimi" not.
- Sağ: üç renkli pill tick (0–30 Risksiz / 30–65 Sınırda / 65+ Yüksek).

Risk hesap mantığı `Core/Services/HybridRiskCalculator` tarafından üretilir; UI sadece görselleştirir.

### 5.9 Patient Banner

Hasta detay sayfasının üstündeki kimlik kartı. `.patient-banner` — beyaz arka, sağ köşede ince mavi radial accent. İsim 1.85rem 700, alt satırda meta (cinsiyet · doğum · yaş · TC).

### 5.10 Hero (`section.hero`)

Anasayfaya özel. Eyebrow → büyük başlık → lead paragraf → geliştirici kutusu → CTA butonları. Hero h1 içinde `<em>` kelimesi sadece mavi renk alır, dekoratif arka plan yok.

## 6. Sayfa şablonu

Yeni sayfa yazarken bu iskelet:

```razor
@page "/route"
@attribute [Microsoft.AspNetCore.Authorization.Authorize]
@rendermode InteractiveServer

<PageTitle>Sayfa Adı — KKDS</PageTitle>

<div class="page-head">
    <div class="title-block">
        <span class="eyebrow">Bölüm Etiketi</span>
        <h2 class="mt-2">Sayfa Başlığı</h2>
        <div class="meta">Tek satır açıklama.</div>
    </div>
    <div class="actions">
        <a class="btn btn-outline-secondary" href="...">İkincil aksiyon</a>
        <a class="btn btn-primary" href="...">Birincil aksiyon</a>
    </div>
</div>

<div class="card">
    <div class="card-header"><strong>Bölüm</strong><span class="eyebrow">açıklama</span></div>
    <div class="card-body">
        <!-- içerik -->
    </div>
</div>
```

Bölüm ayrıcı için `.section-head` (h4 + dashed rule + sağda eyebrow tag).

`MainLayout.razor → UpdateLabel` switch'ine yeni route için bir case ekle — breadcrumb topbar'da görünsün.

## 7. Boyut, köşe ve gölge

| Token | Değer | Kullanım |
|---|---|---|
| `--rad-sm` | 4px | Küçük tick, ufak rozet |
| `--rad-md` | 10px | Form input, küçük uyarı |
| `--rad-lg` | 18px | Kart, tablo wrapper, hero kutusu |
| `--shadow-soft` | hairline + 18px blur | Standart kart |
| `--shadow-card` | hairline + 28px blur | Vurgulu kart, modal benzeri yüzeyler |

## 8. Yeni sayfa eklenirken kontrol listesi

1. Route `MainLayout.razor → UpdateLabel` switch'ine eklendi mi?
2. Sayfa `page-head` ile başlıyor mu?
3. Statik metinler Türkçe mi, dil değişikliği nereden yapılıyor?
4. Sayılar mono font ile mi (`.kpi-mono` veya `<td class="num">`)?
5. Etkileşim gerekiyorsa `@rendermode InteractiveServer` direktifi sayfada var mı? (Layout interactive değil, sayfa olabilir.)
6. Renkler token üzerinden mi geliyor, sabit hex yok mu?
7. Mobil (≤960px) viewport'ta sayfa kırılmıyor mu?

## 9. Dosya rehberi

```
src/DiabetesEarlyDetection.Web/
├── wwwroot/
│   ├── app.css          # tek tasarım dosyası (token, layout, bileşen)
│   ├── layout.js        # sidebar collapse + drawer (vanilla JS)
│   └── favicon.png
├── Components/
│   ├── App.razor                  # font preconnect + layout.js include
│   ├── Layout/
│   │   ├── MainLayout.razor       # grid kabuk, topbar, breadcrumb (statik)
│   │   ├── MainLayout.razor.css   # boş (scoped'tan kaçındık)
│   │   ├── NavMenu.razor          # sidebar navigation
│   │   └── NavMenu.razor.css      # boş
│   ├── Pages/
│   │   ├── Home.razor             # hero + 3 adım feature grid
│   │   ├── Dashboard.razor        # stat-card + RiskDonut + son tahminler
│   │   ├── Predict.razor          # ölçüm formu + risk-meter
│   │   └── Patients/{Index,Detail,Edit}.razor
│   ├── Shared/
│   │   ├── RiskBadge.razor        # rozet
│   │   ├── RiskDonut.razor        # SVG donut
│   │   ├── LegendRow.razor        # donut legend satırı
│   │   ├── ThresholdFlagsList.razor # tıbbi eşik bayrakları listesi
│   │   └── DistributionBar.razor  # yedek bar grafik
│   └── Account/Pages/Login.razor  # iki sütun auth-shell
```

`docs/` altındaki ilgili belgeler:

- `docs/ARCHITECTURE.md` — mimari karar gerekçeleri

## 10. Yapılmayanlar (kasıtlı sınırlamalar)

- Bootstrap utility sınıfları sadece grid sistemi (col-md-*, row.g-3) için kullanılır. Bootstrap'ın card/badge/button stillerini ezdik.
- Dark mode yok. Klinik ortamda doktorlar aydınlık ortamda çalıştığı için ışık teması varsayıldı.
- İkon kütüphanesi yok (Font Awesome / Bootstrap Icons paketi yüklenmedi). 18×18 inline SVG kullanılır — paket boyutu küçük, customize edilebilir.
- Animasyon kütüphanesi yok (Framer Motion / GSAP). CSS transition yeterli.
- Tema değiştirici UI yok. İhtiyaç doğarsa CSS custom property'leri body üzerinde override eden bir `data-theme` sistemi tasarlanır.

## 11. Sürüm notu

Bu doküman v0.4'te yazıldı. Frontend yeniden tasarımı tek session'da yapıldı: krem editöryel temadan soğuk klinik temaya geçildi, IBM Plex font ailesi seçildi, sidebar collapse + mobil drawer eklendi, RiskDonut bileşeni getirildi. Önceki tema kararları için git geçmişine bak.
