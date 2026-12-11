namespace DiabetesEarlyDetection.Core.Entities;

public class MeasurementRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int Pregnancies { get; set; }
    public float Glucose { get; set; }
    public float BloodPressure { get; set; }
    public float SkinThickness { get; set; }
    public float Insulin { get; set; }
    public float BMI { get; set; }
    public float DiabetesPedigreeFunction { get; set; }
    public int Age { get; set; }

    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    public PredictionResult? Prediction { get; set; }
}
