using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using rjwex;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>震动器生理维持参数（#18.1）；替代 VibratorPhysiologyMaintainHelper 硬编码 switch。</summary>
public class CompProperties_VibratorPhysiology : CompProperties
{
    public float mammaryBoost;
    public float prostateBoost;
    public float lubricationBoost;
    public bool plugAnus;

    public CompProperties_VibratorPhysiology() => compClass = typeof(Comp_VibratorPhysiology);
}

public class Comp_VibratorPhysiology : ThingComp
{
    CompProperties_VibratorPhysiology Props => (CompProperties_VibratorPhysiology)props;

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        Pawn pawn = apparel.Wearer;
        if (pawn == null || !pawn.IsAdult()) return;
        VibratorPhysiologyMaintainHelper.TickFromComp(pawn, Props);
    }
}

/// <summary>乳贴 / 乳环渗漏与刺激（#18.2）。</summary>
public class CompProperties_NippleCoverEffects : CompProperties
{
    public float leakReduction;
    public float painStim;
    public float comfortOffset;

    public CompProperties_NippleCoverEffects() => compClass = typeof(Comp_NippleCoverEffects);
}

public class Comp_NippleCoverEffects : ThingComp
{
    public static float GetLeakReductionSum(Pawn pawn)
    {
        float sum = 0f;
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return 0f;
        for (int i = 0; i < worn.Count; i++)
        {
            var c = worn[i]?.TryGetComp<Comp_NippleCoverEffects>();
            if (c != null) sum += c.Props.leakReduction;
        }
        return sum;
    }

    CompProperties_NippleCoverEffects Props => (CompProperties_NippleCoverEffects)props;
}

/// <summary>内裤 / 拘束链乳胶兼容与渗漏盾（#18.4）。</summary>
public class CompProperties_ApparelFluidShield : CompProperties
{
    public float fluidLeakShield;
    public bool latexCompatible;

    public CompProperties_ApparelFluidShield() => compClass = typeof(Comp_ApparelFluidShield);
}

public class Comp_ApparelFluidShield : ThingComp;

/// <summary>贞操具体液访问掩码（#18.6）。</summary>
public class DefModExtension_ChastityFluidAccess : DefModExtension
{
    public bool blocksPenis = true;
    public bool blocksVagina = true;
    public bool blocksAnus;
    public bool allowCatheter;
}

public static class ChastityFluidAccessUtility
{
    public static DefModExtension_ChastityFluidAccess Get(ThingDef def)
        => def?.GetModExtension<DefModExtension_ChastityFluidAccess>();

    public static bool IsChastityGear(ThingDef def)
    {
        if (def == null) return false;
        if (Get(def) != null) return true;
        string n = def.defName;
        return n is "ChastityBelt" or "ChastityBeltO" or "ChastityCage";
    }
}