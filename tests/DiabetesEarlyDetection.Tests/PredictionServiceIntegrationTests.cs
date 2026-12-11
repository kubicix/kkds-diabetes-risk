using DiabetesEarlyDetection.Core.Entities;
using DiabetesEarlyDetection.Core.Ml;
using DiabetesEarlyDetection.Core.Services;

namespace DiabetesEarlyDetection.Tests;

// Entegrasyon testleri: eğitilmiş ML.NET modelini yükleyip
// kritik klinik senaryolarda hibrit servisin doğru karar verdiğini doğrular.
// "dotnet run -- train" en az bir kez koşulmuş olmalı.
public class PredictionServiceIntegrationTests : IClassFixture<TrainedModelFixture>
{
    private readonly PredictionService _service;

    public PredictionServiceIntegrationTests(TrainedModelFixture fixture)
    {
        _service = new PredictionService(fixture.ModelPath, new ThresholdRiskChecker());
    }

    private static DiabetesInput Build(
        float glucose,
        float bloodPressure,
        float bmi,
        int pregnancies = 3,
        float skinThickness = 29,
        float insulin = 125,
        float pedigree = 0.37f,
        int age = 46) => new()
    {
        Pregnancies = pregnancies,
        Glucose = glucose,
        BloodPressure = bloodPressure,
        SkinThickness = skinThickness,
        Insulin = insulin,
        BMI = bmi,
        DiabetesPedigreeFunction = pedigree,
        Age = age
    };

    [Fact]
    public void Test1_tamamen_sağlıklı_profil_Risksiz_döndürür()
    {
        var input = Build(glucose: 90, bloodPressure: 110, bmi: 22,
            pregnancies: 0, skinThickness: 18, insulin: 30, pedigree: 0.2f);

        var result = _service.Predict(input);

        Assert.Empty(result.ThresholdFlags);
        Assert.Equal(RiskLevel.Low, result.RiskLevel);
        Assert.True(result.Probability < 0.30f,
            $"Olasılık beklenenden yüksek: {result.Probability:P0}");
    }

    [Fact]
    public void Test2_sınırda_profilde_eşik_aşılmaz_ama_Yüksek_değildir()
    {
        var input = Build(glucose: 110, bloodPressure: 125, bmi: 28);

        var result = _service.Predict(input);

        Assert.Empty(result.ThresholdFlags);
        // ML doğal olasılığı bu profilde tipik olarak %30-%55 bandında.
        // Bant değişebilir ama "Yüksek" çıkmaması beklenir.
        Assert.NotEqual(RiskLevel.High, result.RiskLevel);
    }

    [Fact]
    public void Test4_glucose_eşik_aşımı_boost_ile_Sınırda_etiketler()
    {
        var input = Build(glucose: 150, bloodPressure: 110, bmi: 24);

        var result = _service.Predict(input);

        Assert.Single(result.ThresholdFlags);
        Assert.Equal("Açlık Kan Şekeri", result.ThresholdFlags[0].Parameter);

        // ML olasılığı düşük olsa bile boost en az 0.35'e çekmeli.
        Assert.True(result.Probability >= 0.35f,
            $"Hibrit olasılık 0.35'in altına düşmemeli: {result.Probability:P2}");
        Assert.NotEqual(RiskLevel.Low, result.RiskLevel);
    }

    [Fact]
    public void Üç_eşik_birden_aşılırsa_Yüksek_Riskli_etiketlenir()
    {
        var input = Build(glucose: 180, bloodPressure: 150, bmi: 32);

        var result = _service.Predict(input);

        Assert.Equal(3, result.ThresholdFlags.Count);
        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.True(result.Probability >= 0.85f,
            $"3 eşik aşımında hibrit olasılık en az 0.85 olmalı: {result.Probability:P2}");
    }

    [Fact]
    public void Eşik_aşılmazsa_hibrit_olasılık_ML_ile_aynı_kalır()
    {
        var input = Build(glucose: 95, bloodPressure: 115, bmi: 22);

        var result = _service.Predict(input);

        Assert.Empty(result.ThresholdFlags);
        Assert.Equal(result.MlProbability, result.Probability);
    }

    [Fact]
    public void Eşik_aşıldığında_hibrit_olasılık_ML_olasılığından_küçük_olamaz()
    {
        var input = Build(glucose: 200, bloodPressure: 145, bmi: 33);

        var result = _service.Predict(input);

        Assert.NotEmpty(result.ThresholdFlags);
        Assert.True(result.Probability >= result.MlProbability,
            "Hibrit olasılık ham ML olasılığından küçük olamaz.");
    }

    [Fact]
    public void ModelVersion_doldurulmuş_olmalı()
    {
        var input = Build(glucose: 100, bloodPressure: 110, bmi: 24);
        var result = _service.Predict(input);

        Assert.False(string.IsNullOrEmpty(result.ModelVersion));
        Assert.StartsWith("FastTree-", result.ModelVersion);
    }
}

public class TrainedModelFixture
{
    public string ModelPath { get; }

    public TrainedModelFixture()
    {
        var repoRoot = FindRepoRoot();
        ModelPath = Path.Combine(repoRoot, "ml", "models", "diabetes-model.zip");
        if (!File.Exists(ModelPath))
        {
            throw new InvalidOperationException(
                $"Eğitilmiş model bulunamadı: {ModelPath}. " +
                "Lütfen 'dotnet run --project src/DiabetesEarlyDetection.Web -- train' komutunu çalıştırın.");
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "DiabetesEarlyDetection.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Solution kökü bulunamadı.");
    }
}
