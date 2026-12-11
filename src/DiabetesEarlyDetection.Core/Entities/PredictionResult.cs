using System.ComponentModel.DataAnnotations;

namespace DiabetesEarlyDetection.Core.Entities;

public class PredictionResult
{
    public int Id { get; set; }
    public int MeasurementRecordId { get; set; }
    public MeasurementRecord MeasurementRecord { get; set; } = null!;

    public float Probability { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public string ModelVersion { get; set; } = string.Empty;
    public DateTime PredictedAt { get; set; } = DateTime.UtcNow;
}

public enum RiskLevel
{
    [Display(Name = "Risksiz")]
    Low = 0,

    [Display(Name = "Sınırda (Prediyabet)")]
    Moderate = 1,

    [Display(Name = "Yüksek Riskli")]
    High = 2
}
