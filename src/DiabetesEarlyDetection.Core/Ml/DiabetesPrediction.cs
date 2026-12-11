using Microsoft.ML.Data;

namespace DiabetesEarlyDetection.Core.Ml;

public class DiabetesPrediction
{
    [ColumnName("PredictedLabel")]
    public bool PredictedLabel { get; set; }

    public float Probability { get; set; }

    public float Score { get; set; }
}
