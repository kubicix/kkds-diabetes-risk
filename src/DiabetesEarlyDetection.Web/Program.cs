using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiabetesEarlyDetection.Web.Components;
using DiabetesEarlyDetection.Web.Components.Account;
using DiabetesEarlyDetection.Core.Ml;
using DiabetesEarlyDetection.Core.Reports;
using DiabetesEarlyDetection.Core.Services;
using DiabetesEarlyDetection.Infrastructure.Data;
using DiabetesEarlyDetection.Infrastructure.Identity;

// QuestPDF Community lisansı akademik / küçük ölçekli kullanımda ücretsiz.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// "dotnet run -- train" çağrısı ML.NET modelini eğitip kaydeder ve çıkar.
// Web sunucusunu başlatmaz.
if (args.Length > 0 && args[0].Equals("train", StringComparison.OrdinalIgnoreCase))
{
    var repoRoot = FindRepoRoot();
    var csvPath = Path.Combine(repoRoot, "ml", "data", "diabetes.csv");
    var modelPath = Path.Combine(repoRoot, "ml", "models", "diabetes-model.zip");

    Console.WriteLine($"Eğitim verisi : {csvPath}");
    Console.WriteLine($"Model çıktı   : {modelPath}");
    Console.WriteLine("Eğitim başlıyor...");

    var report = ModelTrainer.TrainAndSave(csvPath, modelPath);

    Console.WriteLine();
    Console.WriteLine("=== Eğitim Sonuçları ===");
    Console.WriteLine($"Accuracy        : {report.Accuracy:F4}");
    Console.WriteLine($"AUC             : {report.AreaUnderRocCurve:F4}");
    Console.WriteLine($"F1 Score        : {report.F1Score:F4}");
    Console.WriteLine($"Precision (pos) : {report.PositivePrecision:F4}");
    Console.WriteLine($"Recall (pos)    : {report.PositiveRecall:F4}");
    Console.WriteLine($"Kaydedildi      : {report.ModelPath}");
    Console.WriteLine();
    Console.WriteLine("=== Hesaplanan Medyan Değerleri (eksik veri için) ===");
    foreach (var (col, val) in report.ImputedMedians)
    {
        Console.WriteLine($"{col,-25}: {val:F2}");
    }
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
// Blazor Server'da uzun ömürlü SignalR devresinde scoped DbContext sorun çıkarır.
// Bu yüzden hem factory hem de Identity için scoped wrapper kaydediyoruz.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<ApplicationDbContext>(sp =>
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // KKDS dahili bir klinik araç — gerçek bir e-posta sağlayıcımız yok ve
        // doktorlar IdentityNoOpEmailSender'dan onay linkine ulaşamaz.
        // Demo kurulumu için onay zorunluluğunu kaldırıyoruz.
        options.SignIn.RequireConfirmedAccount = false;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

builder.Services.AddSingleton<ThresholdRiskChecker>();
builder.Services.AddSingleton<IPredictionService>(sp =>
{
    var repoRoot = FindRepoRoot();
    var modelPath = Path.Combine(repoRoot, "ml", "models", "diabetes-model.zip");
    var checker = sp.GetRequiredService<ThresholdRiskChecker>();
    return new PredictionService(modelPath, checker);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

// PDF rapor endpoint'i: ilgili hastanın son ölçümlerini içeren tek sayfalık rapor üretir.
app.MapGet("/patients/{id:int}/report", async (
    int id,
    IDbContextFactory<ApplicationDbContext> dbFactory,
    HttpContext http) =>
{
    var doctorName = http.User.Identity?.Name ?? "Bilinmeyen Kullanıcı";

    await using var db = await dbFactory.CreateDbContextAsync();
    var patient = await db.Patients.FindAsync(id);
    if (patient is null) return Results.NotFound();

    var measurements = await db.MeasurementRecords
        .Where(m => m.PatientId == id)
        .Include(m => m.Prediction)
        .OrderByDescending(m => m.RecordedAt)
        .Take(5)
        .ToListAsync();

    if (measurements.Count == 0)
        return Results.BadRequest("Bu hasta için kayıtlı tahmin yok; önce bir ölçüm girilmelidir.");

    var data = new PatientReportData(patient, measurements, doctorName, DateTime.UtcNow);
    var bytes = ReportService.GeneratePatientReport(data);

    var fileName = $"KKDS-rapor-hasta-{id}-{DateTime.Now:yyyyMMdd-HHmm}.pdf";
    return Results.File(bytes, "application/pdf", fileName);
}).RequireAuthorization();

app.Run();


static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "DiabetesEarlyDetection.slnx")))
            return dir.FullName;
        dir = dir.Parent;
    }
    throw new InvalidOperationException(
        "DiabetesEarlyDetection.slnx bulunamadı; uygulamanın repo dizini içinden çalıştırıldığından emin olun.");
}
