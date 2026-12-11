using DiabetesEarlyDetection.Core.Entities;

namespace DiabetesEarlyDetection.Core.Reports;

public record PatientReportData(
    Patient Patient,
    IReadOnlyList<MeasurementRecord> RecentMeasurements,
    string DoctorName,
    DateTime GeneratedAt);
