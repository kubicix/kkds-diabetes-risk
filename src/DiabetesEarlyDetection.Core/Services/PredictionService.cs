using DiabetesEarlyDetection.Core.Entities;
using DiabetesEarlyDetection.Core.Ml;
using Microsoft.ML;

namespace DiabetesEarlyDetection.Core.Services;

public class PredictionService : IPredictionService
{
    private readonly PredictionEngine<DiabetesInput, DiabetesPrediction> _engine;
    private readonly ThresholdRiskChecker _thresholdChecker;
    private readonly object _engineLock = new();

    public string ModelVersion { get; }

    public PredictionService(string modelPath, ThresholdRiskChecker thresholdChecker)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException(
                $"Eğitilmiş model bulunamadı: {modelPath}. Önce 'dotnet run -- train' ile model eğitin.");

        _thresholdChecker = thresholdChecker;

        var mlContext = new MLContext();
        var model = mlContext.Model.Load(modelPath, out _);
        _engine = mlContext.Model.CreatePredictionEngine<DiabetesInput, DiabetesPrediction>(model);

        var fileInfo = new FileInfo(modelPath);
        ModelVersion = $"FastTree-{fileInfo.LastWriteTimeUtc:yyyyMMddHHmm}";
    }

    public PredictionOutcome Predict(DiabetesInput input)
    {
        // PredictionEngine thread-safe değil; aynı anda gelen istekler arasında kilit gerekiyor.
        DiabetesPrediction prediction;
        lock (_engineLock)
        {
            prediction = _engine.Predict(input);
        }

        var thresholdFlags = _thresholdChecker.Evaluate(input);
        var hybridProbability = HybridRiskCalculator.ApplyThresholdBoost(prediction.Probability, thresholdFlags.Count);
        var risk = HybridRiskCalculator.ClassifyRisk(hybridProbability);

        return new PredictionOutcome(
            Probability: hybridProbability,
            MlProbability: prediction.Probability,
            RiskLevel: risk,
            ThresholdFlags: thresholdFlags,
            ModelVersion: ModelVersion);
    }
}
