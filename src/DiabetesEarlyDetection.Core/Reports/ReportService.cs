using QuestPDF.Fluent;

namespace DiabetesEarlyDetection.Core.Reports;

public static class ReportService
{
    public static byte[] GeneratePatientReport(PatientReportData data)
    {
        return new PatientReportDocument(data).GeneratePdf();
    }
}
