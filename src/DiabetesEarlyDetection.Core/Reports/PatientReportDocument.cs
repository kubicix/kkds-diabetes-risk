using System.ComponentModel.DataAnnotations;
using System.Reflection;
using DiabetesEarlyDetection.Core.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DiabetesEarlyDetection.Core.Reports;

public class PatientReportDocument : IDocument
{
    private readonly PatientReportData _data;

    private static readonly string PrimaryColor = Colors.Blue.Darken2;
    private static readonly string SubtleColor = Colors.Grey.Lighten3;

    public PatientReportDocument(PatientReportData data)
    {
        _data = data;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"KKDS Risk Raporu - {_data.Patient.FullName}",
        Author = _data.DoctorName,
        Creator = "Klinik Kontrol Destek Sistemi"
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(2, Unit.Centimetre);
            page.DefaultTextStyle(t => t.FontFamily(Fonts.Calibri).FontSize(10));
            page.PageColor(Colors.White);

            page.Header().Element(ComposeHeader);
            page.Content().Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("KLİNİK KONTROL DESTEK SİSTEMİ")
                    .FontSize(16).Bold().FontColor(PrimaryColor);
                col.Item().Text("Diyabet Risk Değerlendirme Raporu")
                    .FontSize(12).FontColor(Colors.Grey.Darken1);
            });

            row.ConstantItem(160).AlignRight().Column(col =>
            {
                col.Item().Text($"Rapor: {_data.GeneratedAt.ToLocalTime():dd.MM.yyyy HH:mm}")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().Text($"Düzenleyen: {_data.DoctorName}")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        });
    }

    private void ComposeContent(IContainer container)
    {
        container.PaddingVertical(15).Column(col =>
        {
            col.Spacing(12);

            col.Item().LineHorizontal(0.5f).LineColor(PrimaryColor);

            // Hasta bilgileri
            col.Item().Element(ComposePatientInfo);

            // En son ölçüm ve değerlendirme
            var latest = _data.RecentMeasurements.FirstOrDefault();
            if (latest is null)
            {
                col.Item().PaddingTop(20).AlignCenter()
                    .Text("Bu hasta için kayıtlı ölçüm bulunmuyor.")
                    .FontSize(11).Italic().FontColor(Colors.Grey.Darken1);
                return;
            }

            col.Item().Text("Son Ölçüm ve Risk Değerlendirmesi")
                .FontSize(12).Bold().FontColor(PrimaryColor);

            col.Item().Element(c => ComposeMeasurement(c, latest));

            if (latest.Prediction is not null)
            {
                col.Item().Element(c => ComposePrediction(c, latest.Prediction));
            }

            // Geçmiş tablo
            if (_data.RecentMeasurements.Count > 1)
            {
                col.Item().PaddingTop(8).Text("Geçmiş Ölçümler (son 5)")
                    .FontSize(12).Bold().FontColor(PrimaryColor);
                col.Item().Element(ComposeHistory);
            }

            // Açıklama / not
            col.Item().PaddingTop(8).Element(ComposeDisclaimer);
        });
    }

    private void ComposePatientInfo(IContainer container)
    {
        var p = _data.Patient;
        var age = CalculateAge(p.BirthDate);

        container.Background(SubtleColor).Padding(10).Row(row =>
        {
            row.RelativeItem().Column(c =>
            {
                c.Item().Text("Hasta").FontSize(9).FontColor(Colors.Grey.Darken1);
                c.Item().Text(p.FullName).FontSize(13).Bold();
                c.Item().Text($"{age} yaşında · {GenderText(p.Gender)} · {p.BirthDate:dd.MM.yyyy}")
                    .FontSize(10).FontColor(Colors.Grey.Darken2);
                if (!string.IsNullOrEmpty(p.NationalId))
                    c.Item().Text($"Kayıt No: {p.NationalId}").FontSize(9).FontColor(Colors.Grey.Darken1);
            });

            if (!string.IsNullOrEmpty(p.Notes))
            {
                row.ConstantItem(260).Column(c =>
                {
                    c.Item().Text("Notlar").FontSize(9).FontColor(Colors.Grey.Darken1);
                    c.Item().Text(p.Notes).FontSize(9);
                });
            }
        });
    }

    private static void ComposeMeasurement(IContainer container, MeasurementRecord m)
    {
        container.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn();
            });

            void Cell(string label, string value, bool flag = false)
            {
                t.Cell().Element(c =>
                {
                    var inner = c.Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6);
                    inner.Column(col =>
                    {
                        col.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
                        var text = col.Item().Text(value).FontSize(11);
                        if (flag) text.Bold().FontColor(Colors.Red.Darken1);
                    });
                });
            }

            Cell("Açlık Kan Şekeri", $"{m.Glucose:0} mg/dL", m.Glucose > 126);
            Cell("Sistolik Tansiyon", $"{m.BloodPressure:0} mmHg", m.BloodPressure >= 140);
            Cell("Vücut Kitle Endeksi", $"{m.BMI:0.0} kg/m²", m.BMI >= 30);
            Cell("Yaş", $"{m.Age}");

            Cell("Gebelik Sayısı", $"{m.Pregnancies}");
            Cell("Cilt Kalınlığı", $"{m.SkinThickness:0} mm");
            Cell("İnsülin", $"{m.Insulin:0} mu U/ml");
            Cell("Pedigri", $"{m.DiabetesPedigreeFunction:0.00}");
        });
    }

    private static void ComposePrediction(IContainer container, PredictionResult result)
    {
        var (label, badgeColor) = result.RiskLevel switch
        {
            RiskLevel.Low => (DisplayName(result.RiskLevel), Colors.Green.Darken1),
            RiskLevel.Moderate => (DisplayName(result.RiskLevel), Colors.Orange.Darken2),
            RiskLevel.High => (DisplayName(result.RiskLevel), Colors.Red.Darken2),
            _ => ("?", Colors.Grey.Darken1)
        };

        container.PaddingTop(8).Row(row =>
        {
            row.ConstantItem(160).Background(badgeColor).Padding(12).Column(col =>
            {
                col.Item().Text($"{result.Probability:P0}")
                    .FontSize(28).Bold().FontColor(Colors.White);
                col.Item().Text(label).FontSize(11).FontColor(Colors.White);
                col.Item().Text("Hibrit Risk Olasılığı")
                    .FontSize(8).FontColor(Colors.White);
            });

            row.RelativeItem().PaddingLeft(12).Column(col =>
            {
                col.Item().Text("Tahmin Detayı").FontSize(10).Bold();
                col.Item().Text($"Model: {result.ModelVersion}")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().Text($"Tahmin tarihi: {result.PredictedAt.ToLocalTime():dd.MM.yyyy HH:mm}")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().PaddingTop(4).Text("Risk bantları: 0-30% Risksiz · 30-65% Sınırda · 65%+ Yüksek")
                    .FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        });
    }

    private void ComposeHistory(IContainer container)
    {
        container.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                c.RelativeColumn(2);
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn(1.2f);
                c.RelativeColumn(1.5f);
            });

            t.Header(h =>
            {
                static IContainer Style(IContainer c) =>
                    c.DefaultTextStyle(t => t.Bold().FontSize(9)).Background(Colors.Grey.Lighten3).Padding(4);
                h.Cell().Element(Style).Text("Tarih");
                h.Cell().Element(Style).Text("Glucose");
                h.Cell().Element(Style).Text("BP");
                h.Cell().Element(Style).Text("BMI");
                h.Cell().Element(Style).Text("Olasılık");
                h.Cell().Element(Style).Text("Risk");
            });

            foreach (var m in _data.RecentMeasurements)
            {
                static IContainer Cell(IContainer c) => c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4);
                t.Cell().Element(Cell).Text(m.RecordedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm")).FontSize(9);
                t.Cell().Element(Cell).Text($"{m.Glucose:0}").FontSize(9);
                t.Cell().Element(Cell).Text($"{m.BloodPressure:0}").FontSize(9);
                t.Cell().Element(Cell).Text($"{m.BMI:0.0}").FontSize(9);
                t.Cell().Element(Cell).Text(m.Prediction is null ? "—" : $"{m.Prediction.Probability:P0}").FontSize(9);
                t.Cell().Element(Cell).Text(m.Prediction is null ? "—" : DisplayName(m.Prediction.RiskLevel)).FontSize(9);
            }
        });
    }

    private static void ComposeDisclaimer(IContainer container)
    {
        container.Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(col =>
        {
            col.Item().Text("Önemli Bilgi").FontSize(9).Bold().FontColor(Colors.Grey.Darken2);
            col.Item().Text(
                "Bu rapor, bilgisayar destekli bir karar destek sistemi tarafından üretilmiştir ve " +
                "hekim klinik değerlendirmesinin yerini tutmaz. Risk sınıflandırması, hastanın klinik " +
                "geçmişi ve fizik muayene bulguları birlikte değerlendirilmelidir.")
                .FontSize(8).FontColor(Colors.Grey.Darken1);
        });
    }

    private static void ComposeFooter(IContainer container)
    {
        container.AlignCenter().Text(t =>
        {
            t.Span("Klinik Kontrol Destek Sistemi · Sayfa ").FontSize(8).FontColor(Colors.Grey.Darken1);
            t.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Darken1);
            t.Span(" / ").FontSize(8).FontColor(Colors.Grey.Darken1);
            t.TotalPages().FontSize(8).FontColor(Colors.Grey.Darken1);
        });
    }

    private static string DisplayName(RiskLevel level)
    {
        var member = typeof(RiskLevel).GetMember(level.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.Name ?? level.ToString();
    }

    private static int CalculateAge(DateOnly birth)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - birth.Year;
        if (birth > today.AddYears(-age)) age--;
        return age;
    }

    private static string GenderText(Gender g) => g switch
    {
        Gender.Female => "Kadın",
        Gender.Male => "Erkek",
        Gender.Other => "Diğer",
        _ => "—"
    };
}
