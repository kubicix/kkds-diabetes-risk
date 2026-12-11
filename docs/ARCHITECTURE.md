# Mimari Kararlar

Bu belge projeyi ayağa kaldırırken verdiğimiz büyük teknik kararları ve gerekçelerini topluyor. Her başlık küçük bir ADR (architecture decision record) gibi düşünülebilir: sorun, seçenekler, kararı, neden.

Bilinçli olarak kısa tuttuk; her karar için tek paragraflık gerekçe yeterli.

## 1. Neden .NET 10

- Kasım 2025'te çıktı, LTS sürümü — üç yıl resmi destek.
- C# 14 ve performans iyileştirmelerini taşıyor.
- Yeni başlayan bir projede eski SDK seçmek için bir sebep yok.

Alternatifler:

- .NET 9 — STS, sadece 18 ay destek. Uzun ömürlü bir proje için kısa.
- .NET 8 — hâlâ desteklenen LTS ama yeni dil özelliklerini kaçırıyoruz, sebepsiz tutuculuk gibi durur.

## 2. UI tercihi: Blazor Server

- Tamamen C# yazılabiliyor; ekstra JavaScript stack'ine ihtiyaç yok.
- SignalR ile sunucudaki state'i tarayıcıya yansıttığı için ilk yükleme hızlı, ML servisini direkt kullanabiliyor (HTTP API katmanı kurmak gerekmiyor).
- Razor bileşenleri hot reload ile geliştirme döngüsünü kısaltıyor.

Alternatifler ve neden geçildiği:

- **WinForms / WPF** — geliştirmesi en hızlı olan, ama demo için her makineye kurulum gerekir. Web URL'i ile erişim daha pratik.
- **Blazor WebAssembly** — istemci tarafında çalıştığı için ilk yükleme ağır, ML modelini istemciye taşımak zor; sunucuda tutmak daha temiz.
- **ASP.NET Core MVC / Razor Pages** — ekstra JavaScript yazmak gerekir, Blazor Server zaten karşılığını veriyor.

## 3. Karar mekanizması: hibrit (eşik + ML.NET)

Karar mantığı iki aşamalı çalışır. Birinci aşama, tıp literatüründe kabul gören mutlak eşik değerlerini kontrol eder; ikinci aşama, ML.NET üzerinde eğitilmiş bir sınıflandırıcının olasılık çıktısını kullanır. Final etiket ML olasılığı üzerinden konur, eşik bayrakları kullanıcıya ayrıca gösterilir.

**Birinci kat — klasik eşik kontrolü:**

| Parametre | Eşik | Anlamı |
|---|---|---|
| Açlık kan şekeri (Glucose) | > 126 mg/dL | Diyabet göstergesi |
| Sistolik tansiyon (BloodPressure) | ≥ 140 mmHg | Hipertansiyon riski |
| Vücut kitle endeksi (BMI) | ≥ 30 kg/m² | Obezite |

**İkinci kat — ML.NET FastTree**: Pima Indians Diabetes dataset üzerinde eğitilmiş `FastTreeBinaryTrainer` modeli. Sekiz parametrenin tamamı (Pregnancies, Glucose, BloodPressure, SkinThickness, Insulin, BMI, DiabetesPedigreeFunction, Age) girdi olarak verilir; çıktı 0-1 arasında bir olasılık değeridir.

**Sonuç birleştirme**: ML olasılığı eşik bayrak sayısına göre yükseltilir, sonra etiketlenir.

```
flagCount = 0 → final = mlProbability
flagCount = 1 → final = max(mlProbability, 0.35)
flagCount = 2 → final = max(mlProbability, 0.60)
flagCount ≥ 3 → final = max(mlProbability, 0.85)
```

Bu kural ADA klinik kılavuzlarıyla uyumlu çalışır: tek başına 126 mg/dL üzeri açlık glukozu zaten diyabet tanı kriteri sayıldığı için ML'in "düşük risk" demesi onu geçersiz kılamaz. ML olasılığı zaten boost değerinden yüksekse `max` ile değişmez.

Final etiket bu hibrit olasılık üzerinden konur:

- `final < 0.30` → **Risksiz**
- `0.30 ≤ final < 0.65` → **Sınırda (Prediyabet)**
- `final ≥ 0.65` → **Yüksek Riskli**

Eşik bayrakları sonuç ekranında ayrıca listelenir ve hangi parametrelerin tetiklendiği gösterilir. Kullanıcı arayüzünde ham ML olasılığı ve hibrit olasılık yan yana gösterilir; "ML %20 dedi, tıbbi eşik aşımı %35'e yükseltti" şeklindeki dönüşüm şeffaftır.

### Alternatifler

- **Python + ONNX export** — Python tarafında scikit-learn ile eğitip ONNX'e çevirip .NET'te yüklemek mümkün, ama proje C# zorunlu; iki dil yönetmek sebepsiz yük.
- **TorchSharp / Accord.NET** — bu boyutta veride overkill veya bakımsız kütüphaneler.
- **Yalnızca klasik eşik (ML yok)** — ilk prototipteki yaklaşım. "Yapay zeka" iddiasını karşılamadığı ve gelecek genişlemeye kapalı olduğu için tek başına bırakılmadı.

## 4. Veritabanı: SQLite + EF Core

- Tek dosya, kurulum gerektirmiyor.
- Demo kurulumunda PostgreSQL ya da SQL Server kurmak gereksiz iş yükü.
- EF Core 10 ile migration süreci basit; sunumda "ORM kullandık" diyebiliyoruz.

Alternatifler:

- **LocalDB / SQL Server Express** — Windows bağımlılığı, Docker'a sokması zahmetli.
- **PostgreSQL** — ekstra container, ekstra konfigurasyon, bu boyutta gereksiz.
- **JSON dosya** — kayıt sayısı arttıkça bozulur, ORM kullandığımızı söyleyemeyiz.

## 5. Katmanlama: hafif üç katman

```
Web ──▶ Core ◀── Infrastructure
        ▲
        └─────────── Tests
```

- **Core** — domain entity'leri, ML servisi arayüzü, validasyon kuralları. Dış dünyaya bağımlı değil.
- **Infrastructure** — EF Core implementasyonu, migration'lar.
- **Web** — Blazor sayfaları, DI registration, kullanıcıya görünen her şey.

Bilerek **yapmadığımız** şeyler:

- Mediator pattern (CQRS) — bu projede komut sayısı az, ekstra dosya gürültüsü.
- Repository pattern üzerine ekstra UnitOfWork sarmalayıcısı — `DbContext` zaten UoW.
- Specification pattern, AutoMapper — kullanım yeri yok.

Bunlar enterprise projelerde değerli, bu ölçekte sadece dosya sayısını artırır.

## 6. Auth: ASP.NET Core Identity (minimum)

- Sadece `Doktor` kullanıcı türü var; rol matrisi yok.
- Register sayfası kapalı, ilk kullanıcı seed verisi ile gelir.
- Cookie tabanlı session — Blazor Server için doğal seçim.

Eğer "rol bazlı yetkilendirme" kapsama girerse `IdentityRole` kolayca açılabilir; bu kapı kırılmadan açık duruyor.

## 7. PDF: QuestPDF

- Community lisansı akademik kullanımda ücretsiz, MIT-benzeri.
- Fluent API ile yazımı kısa.
- iText'in lisans karmaşası ve PDFSharp'ın eski API'sine göre belirgin avantaj.

## 8. Konteynerleştirme (planlandı, henüz eklenmedi)

- Tek `Dockerfile` (multistage), tek `docker-compose.yml`.
- SQLite dosyası bir volume'a bağlanacak; konteyner yeniden başlasa bile veri kaybolmayacak.
- Kubernetes, Helm, secrets manager gibi şeyler kapsama dahil değil.

## 9. Test stratejisi

- ML servisi için: bilinen high-risk ve low-risk inputların doğru sınıflandığını doğrulayan birkaç unit test.
- Validation kuralları için: sınır değer testleri.
- UI testi yok — bu kapsamda yatırımın geri dönüşü düşük.

Pragmatik hedef: kritik yola güven, %100 coverage peşinde koşma.

## 10. Bilerek dışarıda bıraktıklarımız

| Konu | Karar |
|---|---|
| Çok kiracılı (multi-tenant) yapı | Yok |
| Rol bazlı yetkilendirme | Yok (kapı açık) |
| Mesaj kuyruğu / arka plan işleri | Yok |
| Önbellek katmanı (Redis vb.) | Yok |
| Distributed tracing / metrics | Yok |
| CI/CD pipeline (GitHub Actions vb.) | Opsiyonel, son hafta bakılır |
| Internationalization | Yok, tek dil Türkçe |

Bunların hepsi sorulursa "kapsamda tutmadık, çünkü kullanım senaryosu tek doktor / tek klinik ve veri seti küçük" cevabı verilebilir.

## Bu belgenin yaşam döngüsü

Karar değişirse ilgili başlık güncellenir, eski madde "Eski karar" notuyla aynı başlık altında bırakılır. Böylece mimari değişikliklerin izi kalır.
