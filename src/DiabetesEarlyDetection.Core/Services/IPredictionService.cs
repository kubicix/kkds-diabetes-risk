using DiabetesEarlyDetection.Core.Entities;
using DiabetesEarlyDetection.Core.Ml;

namespace DiabetesEarlyDetection.Core.Services;

public interface IPredictionService
{
    PredictionOutcome Predict(DiabetesInput input);
    string ModelVersion { get; }
}

public record PredictionOutcome(
    float Probability,
    float MlProbability,
    RiskLevel RiskLevel,
    IReadOnlyList<ThresholdFlag> ThresholdFlags,
    string ModelVersion);
