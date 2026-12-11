using DiabetesEarlyDetection.Core.Ml;
using DiabetesEarlyDetection.Core.Services;

namespace DiabetesEarlyDetection.Tests;

public class ThresholdRiskCheckerTests
{
    private readonly ThresholdRiskChecker _sut = new();

    private static DiabetesInput Healthy() => new()
    {
        Pregnancies = 0,
        Glucose = 90,
        BloodPressure = 110,
        SkinThickness = 18,
        Insulin = 30,
        BMI = 22,
        DiabetesPedigreeFunction = 0.2f,
        Age = 30
    };

    [Fact]
    public void Tüm_değerler_normalse_hiç_bayrak_üretmez()
    {
        var flags = _sut.Evaluate(Healthy());
        Assert.Empty(flags);
    }

    [Fact]
    public void Glucose_126dan_büyükse_bayrak_üretir()
    {
        var input = Healthy();
        input.Glucose = 127;

        var flags = _sut.Evaluate(input);

        Assert.Single(flags);
        Assert.Equal("Açlık Kan Şekeri", flags[0].Parameter);
        Assert.Equal(126, flags[0].Threshold);
    }

    [Fact]
    public void Glucose_tam_126_eşikte_bayrak_üretmez()
    {
        // Eşik kuralı "kesin büyük": 126 dahil değil.
        var input = Healthy();
        input.Glucose = 126;

        var flags = _sut.Evaluate(input);

        Assert.Empty(flags);
    }

    [Fact]
    public void BloodPressure_140_veya_üzeriyse_bayrak_üretir()
    {
        var input = Healthy();
        input.BloodPressure = 140;

        var flags = _sut.Evaluate(input);

        Assert.Single(flags);
        Assert.Equal("Sistolik Tansiyon", flags[0].Parameter);
        Assert.Equal(140, flags[0].Threshold);
    }

    [Fact]
    public void BMI_30_veya_üzeriyse_bayrak_üretir()
    {
        var input = Healthy();
        input.BMI = 30;

        var flags = _sut.Evaluate(input);

        Assert.Single(flags);
        Assert.Equal("Vücut Kitle Endeksi", flags[0].Parameter);
        Assert.Equal(30, flags[0].Threshold);
    }

    [Fact]
    public void Üç_eşik_birden_aşılırsa_üç_bayrak_üretir()
    {
        var input = Healthy();
        input.Glucose = 180;
        input.BloodPressure = 150;
        input.BMI = 32;

        var flags = _sut.Evaluate(input);

        Assert.Equal(3, flags.Count);
        Assert.Contains(flags, f => f.Parameter == "Açlık Kan Şekeri");
        Assert.Contains(flags, f => f.Parameter == "Sistolik Tansiyon");
        Assert.Contains(flags, f => f.Parameter == "Vücut Kitle Endeksi");
    }

    [Fact]
    public void Bayrak_açıklamasında_değer_ve_eşik_doğru_taşınır()
    {
        var input = Healthy();
        input.Glucose = 180;

        var flag = _sut.Evaluate(input).Single();

        Assert.Equal(180, flag.Value);
        Assert.Equal(126, flag.Threshold);
        Assert.Equal("mg/dL", flag.Unit);
        Assert.Contains("126", flag.Description);
    }
}
