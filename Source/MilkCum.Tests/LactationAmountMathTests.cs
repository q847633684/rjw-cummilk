using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

/// <summary>已弃用的旧 L 衰减与补药校正纯公式（无游戏运行态）。</summary>
public class LactationAmountMathTests
{
    [Fact]
    public void DailyDecay_IsAPlusKL()
    {
        float d = LactationAmountMath.DailyDecay(lactationAmount: 10f, a: 0.2f, k: 0.01f);
        Assert.Equal(0.3f, d, precision: 5);
    }

    [Fact]
    public void DailyDecay_NonPositiveA_IsZero()
    {
        Assert.Equal(0f, LactationAmountMath.DailyDecay(5f, a: 0f), precision: 5);
        Assert.Equal(0f, LactationAmountMath.DailyDecay(5f, a: -1f), precision: 5);
    }

    [Fact]
    public void ApplyDecayStep_ReducesAndClampsToEpsilon()
    {
        float step = 200f / 60000f;
        float next = LactationAmountMath.ApplyDecayStep(
            currentL: 1f,
            dailyDecay: 0.3f,
            stepDays: step,
            endEpsilon: 1E-5f);
        Assert.InRange(next, 0.998f, 0.9991f);

        float tiny = LactationAmountMath.ApplyDecayStep(
            currentL: 1E-6f,
            dailyDecay: 1f,
            stepDays: 1f,
            endEpsilon: 1E-5f);
        Assert.Equal(0f, tiny, precision: 8);
    }

    [Fact]
    public void DrugCorrection_UsesActualMergedNotRaw()
    {
        // bodySize 削弱后 actual=0.4，目标 Δs=0.25 → 校正 −0.15
        float corr = LactationAmountMath.DrugCorrectionDeltaS(targetDeltaS: 0.25f, actualMergedSeverity: 0.4f);
        Assert.Equal(-0.15f, corr, precision: 5);

        float same = LactationAmountMath.DrugCorrectionDeltaS(0.5f, 0.5f);
        Assert.Equal(0f, same, precision: 5);
    }

    [Fact]
    public void ApplyDrugMergeCorrection_NeverBelowLBefore()
    {
        // 高耐受：目标 Δs 远小于已并入 raw → 负校正，但最终 L ≥ lBefore
        float l = LactationAmountMath.ApplyDrugMergeCorrection(
            lBefore: 2f,
            actualMergedSeverity: 0.5f,
            targetDeltaS: 0.05f,
            doseToLFactor: 1f);
        Assert.Equal(2.05f, l, precision: 5);
        Assert.True(l >= 2f);

        // 极端：目标 Δs≤0 时仍不低于 lBefore
        float floor = LactationAmountMath.ApplyDrugMergeCorrection(
            lBefore: 3f,
            actualMergedSeverity: 1f,
            targetDeltaS: -0.5f,
            doseToLFactor: 1f);
        Assert.Equal(3f, floor, precision: 5);
    }

    [Fact]
    public void ApplyDrugMergeCorrection_BoostsWhenTargetAboveActual()
    {
        float l = LactationAmountMath.ApplyDrugMergeCorrection(
            lBefore: 1f,
            actualMergedSeverity: 0.3f,
            targetDeltaS: 0.5f,
            doseToLFactor: 1f);
        Assert.Equal(1.5f, l, precision: 5);
    }

    [Fact]
    public void ApplyDrugMergeCorrection_Handshake_ActualZeroAppliesFullTarget()
    {
        // 无合并进水记录：actual=0 → 整份 Δs 补入
        float l = LactationAmountMath.ApplyDrugMergeCorrection(
            lBefore: 1.2f,
            actualMergedSeverity: 0f,
            targetDeltaS: 0.4f);
        Assert.Equal(1.6f, l, precision: 5);
    }

    [Fact]
    public void ApplyDrugMergeCorrection_Handshake_IdenticalActualNeedsNoCorrection()
    {
        float l = LactationAmountMath.ApplyDrugMergeCorrection(
            lBefore: 2f,
            actualMergedSeverity: 0.5f,
            targetDeltaS: 0.5f);
        Assert.Equal(2.5f, l, precision: 5);
        Assert.Equal(0f, LactationAmountMath.DrugCorrectionDeltaS(0.5f, 0.5f), precision: 5);
    }
}
