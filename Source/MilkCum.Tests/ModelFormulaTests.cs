using MilkCum.Core.Settings;
using NUnit.Framework;

namespace MilkCum.Tests;

/// <summary>四层模型纯函数：压力 / 激素驱动（InternalsVisibleTo）。</summary>
[TestFixture]
public class ModelFormulaTests
{
    const float Eps = 1e-4f;

    [SetUp]
    public void SetUp()
    {
        MilkCumSettings.enablePressureFactor = true;
        MilkCumSettings.pressureFactorPc = 0.9f;
        MilkCumSettings.pressureFactorB = 6f;
        MilkCumSettings.pressureFactorMin = 0.02f;
        MilkCumSettings.enableHormoneSaturation = true;
        MilkCumSettings.hormoneSaturationA = 1f;
        MilkCumSettings.hormoneSaturationLRef = 1f;
    }

    [Test]
    public void GetPressureFactor_AtZero_IsOne()
    {
        Assert.That(MilkCumSettings.GetPressureFactor(0f), Is.EqualTo(1f).Within(Eps));
    }

    [Test]
    public void GetPressureFactor_Disabled_IsOne()
    {
        MilkCumSettings.enablePressureFactor = false;
        Assert.That(MilkCumSettings.GetPressureFactor(1f), Is.EqualTo(1f).Within(Eps));
    }

    [Test]
    public void GetPressureFactor_HighFullness_BelowOne()
    {
        float f = MilkCumSettings.GetPressureFactor(1f);
        Assert.That(f, Is.LessThan(0.5f));
        Assert.That(f, Is.GreaterThanOrEqualTo(MilkCumSettings.pressureFactorMin - Eps));
    }

    [Test]
    public void GetEffectiveDrive_ZeroL_IsZero()
    {
        Assert.That(MilkCumSettings.GetEffectiveDrive(0f), Is.EqualTo(0f).Within(Eps));
    }

    [Test]
    public void GetEffectiveDrive_SaturationOff_EqualsL()
    {
        MilkCumSettings.enableHormoneSaturation = false;
        Assert.That(MilkCumSettings.GetEffectiveDrive(1.5f), Is.EqualTo(1.5f).Within(Eps));
    }

    [Test]
    public void GetEffectiveDrive_AtLRef_NormalizedNearLRef()
    {
        // L = LRef=1, h=1 → drive = L * 1 = 1
        float drive = MilkCumSettings.GetEffectiveDrive(1f);
        Assert.That(drive, Is.EqualTo(1f).Within(0.02f));
    }
}
