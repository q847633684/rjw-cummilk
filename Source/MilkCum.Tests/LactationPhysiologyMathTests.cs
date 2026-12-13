using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class LactationPhysiologyMathTests
{
    [Fact]
    public void PostpartumCurve_UsesBirthTickPhases()
    {
        Assert.Equal(1f, LactationPhysiologyMath.PostpartumFlowMult(-1, 1000), precision: 4);
        Assert.Equal(0.6f, LactationPhysiologyMath.PostpartumFlowMult(1000, 1000), precision: 4);
        Assert.Equal(0.6f, LactationPhysiologyMath.PostpartumFlowMult(1000, 1000 + 59999), precision: 4);
        Assert.Equal(1.3f, LactationPhysiologyMath.PostpartumFlowMult(1000, 1000 + 60000), precision: 4);
        Assert.Equal(1.3f, LactationPhysiologyMath.PostpartumFlowMult(1000, 1000 + 179999), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.PostpartumFlowMult(1000, 1000 + 180000), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.PostpartumFlowMult(2000, 1000), precision: 4);
    }

    [Fact]
    public void Circadian_DoesNotStackSleepAndNight()
    {
        Assert.Equal(1.12f, LactationPhysiologyMath.CircadianFlowMult(false, 23), precision: 4);
        Assert.Equal(1.06f, LactationPhysiologyMath.CircadianFlowMult(true, 22), precision: 4);
        Assert.Equal(1.06f, LactationPhysiologyMath.CircadianFlowMult(true, 5), precision: 4);
        Assert.Equal(0.95f, LactationPhysiologyMath.CircadianFlowMult(true, 6), precision: 4);
        Assert.Equal(0.95f, LactationPhysiologyMath.CircadianFlowMult(true, 12), precision: 4);
    }

    [Fact]
    public void BloodLoss_StaysOneUntilPointThreeThenFallsToPointThree()
    {
        Assert.Equal(1f, LactationPhysiologyMath.BloodLossFlowMult(0.30f), precision: 4);
        Assert.Equal(0.30f, LactationPhysiologyMath.BloodLossFlowMult(1f), precision: 4);
        Assert.Equal(0.65f, LactationPhysiologyMath.BloodLossFlowMult(0.65f), precision: 4);
    }

    [Fact]
    public void Fertility_MaintainedUsesStageFactor_ThenRecoversByReserve()
    {
        Assert.Equal(0.05f, LactationPhysiologyMath.LactationFertilityFactor(true, true, 1f), precision: 4);
        Assert.Equal(0.05f, LactationPhysiologyMath.LactationFertilityFactor(true, false, 1f), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.LactationFertilityFactor(true, false, 0f), precision: 4);
        Assert.Equal(0.40f, LactationPhysiologyMath.LactationFertilityFactor(false, true, 0.2f), precision: 4);
        Assert.Equal(0.70f, LactationPhysiologyMath.LactationFertilityFactor(false, false, 0.5f), precision: 4);
    }

    [Fact]
    public void RjwFertility_AppliesFloorWhenStageAlreadyCounted()
    {
        Assert.Equal(1f, LactationPhysiologyMath.RjwLactationFertilityMultiplier(true, true, true, 1f, 0.85f, 0.05f), precision: 4);
        Assert.Equal(0.05f, LactationPhysiologyMath.RjwLactationFertilityMultiplier(true, false, true, 1f, 0.85f, 0.05f), precision: 4);

        float raised = LactationPhysiologyMath.RjwLactationFertilityMultiplier(false, true, true, 1f, 0.05f, 0.40f);
        Assert.Equal(0.05f / 0.40f, raised, precision: 4);
        Assert.Equal(0.85f, LactationPhysiologyMath.RjwLactationFertilityMultiplier(false, true, true, 1f, 0.85f, 0.40f), precision: 4);

        float nonMilkable = LactationPhysiologyMath.RjwLactationFertilityMultiplier(false, true, true, 1f, 0.85f, 0.05f);
        Assert.Equal(1f, nonMilkable, precision: 4);

        Assert.Equal(0.05f, LactationPhysiologyMath.RjwLactationFertilityMultiplier(false, false, true, 1f, 0.05f, 0.40f), precision: 4);
        Assert.Equal(0.34f, LactationPhysiologyMath.RjwLactationFertilityMultiplier(false, false, true, 1f, 0.85f, 0.40f), precision: 4);
        Assert.Equal(0.85f, LactationPhysiologyMath.RjwLactationFertilityMultiplier(false, false, false, 0f, 0.85f, 0.40f), precision: 4);
    }

    [Fact]
    public void PostpartumRelief_KeepsFloorAndRemovesOnlyWhenTimeEnds()
    {
        Assert.Equal(0.001f, LactationPhysiologyMath.PostpartumSeverityAfterRelief(0.001f), precision: 4);
        Assert.Equal(0.15f, LactationPhysiologyMath.PostpartumSeverityAfterRelief(0.20f), precision: 4);
        Assert.Equal(0.001f, LactationPhysiologyMath.PostpartumSeverityAfterRelief(0.03f), precision: 4);
        Assert.Equal(0.0005f, LactationPhysiologyMath.PostpartumSeverityAfterRelief(0.0005f), precision: 4);
        Assert.False(LactationPhysiologyMath.ShouldRemovePostpartum(1));
        Assert.True(LactationPhysiologyMath.ShouldRemovePostpartum(0));
        Assert.True(LactationPhysiologyMath.ShouldRemovePostpartum(-10));
    }

    [Fact]
    public void RemainingRatio_UsesBaselineFloorAndClamps()
    {
        Assert.Equal(1f, LactationPhysiologyMath.RemainingRatio(7f, 0f), precision: 4);
        Assert.Equal(0.5f, LactationPhysiologyMath.RemainingRatio(3.5f, 7f), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.RemainingRatio(14f, 7f), precision: 4);
        Assert.Equal(0f, LactationPhysiologyMath.RemainingRatio(-1f, 7f), precision: 4);
    }

    [Fact]
    public void BloodLoss_ClampsOutsideTheCurve()
    {
        Assert.Equal(1f, LactationPhysiologyMath.BloodLossFlowMult(0f), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.BloodLossFlowMult(0.10f), precision: 4);
        Assert.Equal(0.30f, LactationPhysiologyMath.BloodLossFlowMult(1.5f), precision: 4);
    }

    [Fact]
    public void SessionRecovery_RequiresSufficientEmptying_AndGentleSkipsBump()
    {
        Assert.False(LactationPhysiologyMath.SessionReachedEmptying(0.34f));
        Assert.True(LactationPhysiologyMath.SessionReachedEmptying(0.35f));
        Assert.False(LactationPhysiologyMath.SessionReachedEmptying(0.45f, postDrugWithdrawal: true));
        Assert.True(LactationPhysiologyMath.SessionReachedEmptying(0.50f, postDrugWithdrawal: true));
        Assert.Equal(0.85f, LactationPhysiologyMath.ApplyWithdrawalDrainEfficiency(1f, true), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.ApplyWithdrawalDrainEfficiency(1f, false), precision: 4);
        Assert.Equal(0.80f, LactationPhysiologyMath.WeaningFactorAfterRecovery(0.80f, true), precision: 4);
        Assert.Equal(0.85f, LactationPhysiologyMath.WeaningFactorAfterRecovery(0.80f, false), precision: 4);
        Assert.Equal(1f, LactationPhysiologyMath.WeaningFactorAfterRecovery(0.98f, false), precision: 4);
    }

    [Fact]
    public void BreastVisualSeverityDelta_TwoSegments()
    {
        Assert.Equal(0f, LactationPhysiologyMath.BreastVisualSeverityDelta(0.29f), precision: 4);
        Assert.Equal(0f, LactationPhysiologyMath.BreastVisualSeverityDelta(0.30f), precision: 4);
        Assert.InRange(LactationPhysiologyMath.BreastVisualSeverityDelta(0.65f), 0.04f, 0.06f);
        Assert.Equal(0.10f, LactationPhysiologyMath.BreastVisualSeverityDelta(1.0f), precision: 4);
        Assert.InRange(LactationPhysiologyMath.BreastVisualSeverityDelta(1.1f), 0.18f, 0.20f);
        Assert.Equal(0.28f, LactationPhysiologyMath.BreastVisualSeverityDelta(1.2f), precision: 4);
        Assert.Equal(0.10f, LactationPhysiologyMath.BreastVisualSeverityDelta(1.2f, 1f), precision: 4);
        Assert.Equal(0.10f, LactationPhysiologyMath.BreastVisualSeverityDelta(1.05f, 0.8f), precision: 4);
    }

    [Fact]
    public void HighPressureLustDecay_Gradient()
    {
        Assert.Equal(0f, LactationPhysiologyMath.HighPressureLustDecayPerDay(0.49f), precision: 4);
        Assert.Equal(0f, LactationPhysiologyMath.HighPressureLustDecayPerDay(0.5f), precision: 4);
        Assert.InRange(LactationPhysiologyMath.HighPressureLustDecayPerDay(0.75f), 0.025f, 0.035f);
        Assert.Equal(0.06f, LactationPhysiologyMath.HighPressureLustDecayPerDay(1.0f), precision: 4);
        Assert.Equal(0.06f, LactationPhysiologyMath.HighPressureLustDecayPerDay(1.2f), precision: 4);
    }
}
