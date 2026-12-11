using DiabetesEarlyDetection.Core.Ml;

namespace DiabetesEarlyDetection.Core.Services;

public class ThresholdRiskChecker
{
    public IReadOnlyList<ThresholdFlag> Evaluate(DiabetesInput input)
    {
        var flags = new List<ThresholdFlag>();

        if (input.Glucose > 126)
        {
            flags.Add(new ThresholdFlag(
                Parameter: "Açlık Kan Şekeri",
                Value: input.Glucose,
                Threshold: 126,
                Unit: "mg/dL",
                Description: "Açlık kan şekeri 126 mg/dL üzerinde — diyabet göstergesi olarak değerlendirilir."));
        }

        if (input.BloodPressure >= 140)
        {
            flags.Add(new ThresholdFlag(
                Parameter: "Sistolik Tansiyon",
                Value: input.BloodPressure,
                Threshold: 140,
                Unit: "mmHg",
                Description: "Sistolik tansiyon 140 mmHg ve üzerinde — hipertansiyon riski."));
        }

        if (input.BMI >= 30)
        {
            flags.Add(new ThresholdFlag(
                Parameter: "Vücut Kitle Endeksi",
                Value: input.BMI,
                Threshold: 30,
                Unit: "kg/m²",
                Description: "BMI 30 ve üzerinde — obezite, diyabet için anlamlı risk faktörü."));
        }

        return flags;
    }
}

public record ThresholdFlag(
    string Parameter,
    float Value,
    float Threshold,
    string Unit,
    string Description);
