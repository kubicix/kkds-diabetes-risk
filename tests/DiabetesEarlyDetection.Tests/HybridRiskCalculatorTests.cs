using DiabetesEarlyDetection.Core.Entities;
using DiabetesEarlyDetection.Core.Services;

namespace DiabetesEarlyDetection.Tests;

public class HybridRiskCalculatorTests
{
    [Theory]
    [InlineData(0.05f, 0, 0.05f)]   // bayrak yok → ML aynen
    [InlineData(0.50f, 0, 0.50f)]   // bayrak yok → ML aynen
    [InlineData(0.10f, 1, 0.35f)]   // 1 bayrak → en az 0.35
    [InlineData(0.40f, 1, 0.40f)]   // ML zaten boost'tan yüksek → max ML
    [InlineData(0.10f, 2, 0.60f)]   // 2 bayrak → en az 0.60
    [InlineData(0.70f, 2, 0.70f)]   // ML zaten boost'tan yüksek → max ML
    [InlineData(0.10f, 3, 0.85f)]   // 3 bayrak → en az 0.85
    [InlineData(0.95f, 3, 0.95f)]   // ML zaten boost'tan yüksek → max ML
    [InlineData(0.10f, 5, 0.85f)]   // 3'ten fazla → yine 0.85 (kural sabit)
    public void Boost_kuralı_doğru_alt_sınır_uygular(float mlProbability, int flagCount, float expected)
    {
        var result = HybridRiskCalculator.ApplyThresholdBoost(mlProbability, flagCount);
        Assert.Equal(expected, result, 3);
    }

    [Theory]
    [InlineData(0.00f, RiskLevel.Low)]
    [InlineData(0.15f, RiskLevel.Low)]
    [InlineData(0.299f, RiskLevel.Low)]
    [InlineData(0.30f, RiskLevel.Moderate)]
    [InlineData(0.45f, RiskLevel.Moderate)]
    [InlineData(0.649f, RiskLevel.Moderate)]
    [InlineData(0.65f, RiskLevel.High)]
    [InlineData(0.85f, RiskLevel.High)]
    [InlineData(1.00f, RiskLevel.High)]
    public void Sınıflandırma_olasılık_bantlarına_göre_etiketler(float probability, RiskLevel expected)
    {
        var result = HybridRiskCalculator.ClassifyRisk(probability);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Tek_eşik_aşımı_Sınırda_etiketine_yol_açar()
    {
        // Senaryo: ML modeli %20 dedi, 1 eşik aşıldı → boost ile %35 → Sınırda.
        // Test 4'ün davranışını birim test seviyesinde doğrular.
        var boosted = HybridRiskCalculator.ApplyThresholdBoost(0.20f, 1);
        var label = HybridRiskCalculator.ClassifyRisk(boosted);

        Assert.Equal(0.35f, boosted, 3);
        Assert.Equal(RiskLevel.Moderate, label);
    }

    [Fact]
    public void Eşik_aşımı_yoksa_düşük_ML_olasılığı_Risksiz_kalır()
    {
        // Senaryo: ML modeli %1 dedi, eşik aşılmadı → boost olmaz → Risksiz.
        // Test 1 ve 3'ün davranışını doğrular.
        var boosted = HybridRiskCalculator.ApplyThresholdBoost(0.01f, 0);
        var label = HybridRiskCalculator.ClassifyRisk(boosted);

        Assert.Equal(0.01f, boosted, 3);
        Assert.Equal(RiskLevel.Low, label);
    }

    [Fact]
    public void Üç_eşik_aşımı_minimum_85_garantiler()
    {
        // Senaryo: ML modeli %50 dedi ama 3 eşik birden aşıldı → boost %85.
        var boosted = HybridRiskCalculator.ApplyThresholdBoost(0.50f, 3);
        var label = HybridRiskCalculator.ClassifyRisk(boosted);

        Assert.Equal(0.85f, boosted, 3);
        Assert.Equal(RiskLevel.High, label);
    }
}
