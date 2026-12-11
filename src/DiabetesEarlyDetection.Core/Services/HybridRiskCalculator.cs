using DiabetesEarlyDetection.Core.Entities;

namespace DiabetesEarlyDetection.Core.Services;

// Hibrit karar mantığı tek noktada toplanıyor — hem PredictionService tarafından
// üretim çağrılarında, hem de birim testlerden doğrulanabilsin diye saf statik.
public static class HybridRiskCalculator
{
    // Aşılan tıbbi eşik sayısı ML olasılığına alt sınır koyar.
    // 0 → ML aynen, 1 → en az 0.35, 2 → en az 0.60, 3+ → en az 0.85.
    public static float ApplyThresholdBoost(float mlProbability, int flagCount) => flagCount switch
    {
        <= 0 => mlProbability,
        1 => Math.Max(mlProbability, 0.35f),
        2 => Math.Max(mlProbability, 0.60f),
        _ => Math.Max(mlProbability, 0.85f)
    };

    // Final etiket hibrit olasılık üzerinden konur.
    public static RiskLevel ClassifyRisk(float probability) => probability switch
    {
        < 0.30f => RiskLevel.Low,
        < 0.65f => RiskLevel.Moderate,
        _ => RiskLevel.High
    };
}
