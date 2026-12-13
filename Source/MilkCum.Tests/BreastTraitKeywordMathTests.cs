using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class BreastTraitKeywordMathTests
{
    [Fact]
    public void Matches_VariantNames_AndRejectsEmbeddedFragments()
    {
        Assert.True(BreastTraitKeywordMath.Matches("AlienBionicBreasts", "Bionic"));
        Assert.True(BreastTraitKeywordMath.Matches("VREA_BionicBreasts", "Bionic"));
        Assert.True(BreastTraitKeywordMath.Matches("SlimeBreasts", "Slime"));
        Assert.True(BreastTraitKeywordMath.Matches("FeaturelessChest", "Featureless"));
        Assert.True(BreastTraitKeywordMath.Matches("CowBreasts", "CowBreast"));
        Assert.True(BreastTraitKeywordMath.Matches("PegBreasts", "PegBreast"));
        Assert.False(BreastTraitKeywordMath.Matches("DemonicBreasts", "Demon"));
        Assert.False(BreastTraitKeywordMath.Matches("Bionics", "Bionic"));
        Assert.False(BreastTraitKeywordMath.Matches("Academic", "Demon"));
        Assert.False(BreastTraitKeywordMath.Matches("MechanoidBreasts", "MechBreast"));
        Assert.True(BreastTraitKeywordMath.Matches("MechanoidBreasts", "MechanoidBreast"));
        Assert.True(BreastTraitKeywordMath.Matches("MechanicalBreasts", "MechanicalBreast"));
        Assert.False(BreastTraitKeywordMath.Matches("ResinousBreasts", "ResinBreast"));
        Assert.True(BreastTraitKeywordMath.Matches("ResinousBreasts", "ResinousBreast"));
        Assert.False(BreastTraitKeywordMath.Matches("MechArm", "MechBreast"));
        Assert.False(BreastTraitKeywordMath.Matches("Resin", "ResinBreast"));
    }
}
