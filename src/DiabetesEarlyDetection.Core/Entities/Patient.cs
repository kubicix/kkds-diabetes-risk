namespace DiabetesEarlyDetection.Core.Entities;

public class Patient
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public Gender Gender { get; set; }
    public string? NationalId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<MeasurementRecord> Measurements { get; set; } = new();
}

public enum Gender
{
    Female = 0,
    Male = 1,
    Other = 2
}
