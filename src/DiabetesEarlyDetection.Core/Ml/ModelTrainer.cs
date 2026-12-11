using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.FastTree;

namespace DiabetesEarlyDetection.Core.Ml;

public static class ModelTrainer
{
    private static readonly string[] FeatureColumns =
    [
        nameof(DiabetesInput.Pregnancies),
        nameof(DiabetesInput.Glucose),
        nameof(DiabetesInput.BloodPressure),
        nameof(DiabetesInput.SkinThickness),
        nameof(DiabetesInput.Insulin),
        nameof(DiabetesInput.BMI),
        nameof(DiabetesInput.DiabetesPedigreeFunction),
        nameof(DiabetesInput.Age)
    ];

    // Pima dataset'te bu kolonlarda 0 değeri biyolojik olarak imkansız (eksik veri anlamında).
    // Eğitim öncesi medyanla dolduruyoruz; aksi halde model bu feature'ları görmezden geliyor.
    private static readonly string[] ColumnsToImpute =
    [
        nameof(DiabetesInput.Glucose),
        nameof(DiabetesInput.BloodPressure),
        nameof(DiabetesInput.SkinThickness),
        nameof(DiabetesInput.Insulin),
        nameof(DiabetesInput.BMI)
    ];

    public static TrainingReport TrainAndSave(string csvPath, string modelOutputPath, int? seed = 42)
    {
        if (!File.Exists(csvPath))
            throw new FileNotFoundException($"Eğitim verisi bulunamadı: {csvPath}");

        var mlContext = new MLContext(seed);

        var rawData = mlContext.Data.LoadFromTextFile<DiabetesInput>(
            path: csvPath,
            hasHeader: true,
            separatorChar: ',');

        var rows = mlContext.Data
            .CreateEnumerable<DiabetesInput>(rawData, reuseRowObject: false)
            .ToList();

        var medianReport = ImputeMissingWithMedian(rows);
        var imputed = mlContext.Data.LoadFromEnumerable(rows);

        var split = mlContext.Data.TrainTestSplit(imputed, testFraction: 0.2, seed: seed);

        var pipeline = mlContext.Transforms
            .Concatenate("Features", FeatureColumns)
            .Append(mlContext.Transforms.NormalizeMinMax("Features"))
            .Append(mlContext.BinaryClassification.Trainers.FastTree(
                new FastTreeBinaryTrainer.Options
                {
                    NumberOfLeaves = 32,
                    NumberOfTrees = 200,
                    LearningRate = 0.05,
                    MinimumExampleCountPerLeaf = 5,
                    LabelColumnName = "Label",
                    FeatureColumnName = "Features"
                }));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = mlContext.BinaryClassification.Evaluate(predictions);

        var outputDir = Path.GetDirectoryName(modelOutputPath);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        mlContext.Model.Save(model, split.TrainSet.Schema, modelOutputPath);

        return new TrainingReport(
            ModelPath: modelOutputPath,
            Accuracy: metrics.Accuracy,
            AreaUnderRocCurve: metrics.AreaUnderRocCurve,
            F1Score: metrics.F1Score,
            PositivePrecision: metrics.PositivePrecision,
            PositiveRecall: metrics.PositiveRecall,
            ImputedMedians: medianReport,
            TrainedAt: DateTime.UtcNow);
    }

    private static IReadOnlyDictionary<string, float> ImputeMissingWithMedian(List<DiabetesInput> rows)
    {
        var medians = new Dictionary<string, float>();

        foreach (var column in ColumnsToImpute)
        {
            var values = rows
                .Select(r => GetValue(r, column))
                .Where(v => v > 0)
                .OrderBy(v => v)
                .ToList();

            if (values.Count == 0) continue;

            var median = values.Count % 2 == 1
                ? values[values.Count / 2]
                : (values[(values.Count / 2) - 1] + values[values.Count / 2]) / 2f;

            medians[column] = median;

            foreach (var row in rows)
            {
                if (GetValue(row, column) == 0)
                    SetValue(row, column, median);
            }
        }

        return medians;
    }

    private static float GetValue(DiabetesInput input, string column) => column switch
    {
        nameof(DiabetesInput.Glucose) => input.Glucose,
        nameof(DiabetesInput.BloodPressure) => input.BloodPressure,
        nameof(DiabetesInput.SkinThickness) => input.SkinThickness,
        nameof(DiabetesInput.Insulin) => input.Insulin,
        nameof(DiabetesInput.BMI) => input.BMI,
        _ => throw new ArgumentException($"Bilinmeyen kolon: {column}")
    };

    private static void SetValue(DiabetesInput input, string column, float value)
    {
        switch (column)
        {
            case nameof(DiabetesInput.Glucose): input.Glucose = value; break;
            case nameof(DiabetesInput.BloodPressure): input.BloodPressure = value; break;
            case nameof(DiabetesInput.SkinThickness): input.SkinThickness = value; break;
            case nameof(DiabetesInput.Insulin): input.Insulin = value; break;
            case nameof(DiabetesInput.BMI): input.BMI = value; break;
            default: throw new ArgumentException($"Bilinmeyen kolon: {column}");
        }
    }
}

public record TrainingReport(
    string ModelPath,
    double Accuracy,
    double AreaUnderRocCurve,
    double F1Score,
    double PositivePrecision,
    double PositiveRecall,
    IReadOnlyDictionary<string, float> ImputedMedians,
    DateTime TrainedAt);
