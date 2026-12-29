using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public abstract class ThoughtWorker_LatexLayerRejectionBase : ThoughtWorker
{
    protected abstract int Layer { get; }

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        float sev = LatexAssimilationSystem.GetWorstLayerRejectionSeverity(p, Layer);
        if (sev < 0f) return ThoughtState.Inactive;
        if (sev < LatexAssimilationSystem.Stage2Threshold) return ThoughtState.ActiveAtStage(0);
        if (sev < LatexAssimilationSystem.Stage3Threshold) return ThoughtState.ActiveAtStage(1);
        if (sev < LatexAssimilationSystem.Stage4Threshold) return ThoughtState.ActiveAtStage(2);
        return ThoughtState.Inactive;
    }
}

public class ThoughtWorker_LatexLayerRejection_Layer1 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 1;
}

public class ThoughtWorker_LatexLayerRejection_Layer2 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 2;
}

public class ThoughtWorker_LatexLayerRejection_Layer3 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 3;
}

public class ThoughtWorker_LatexLayerRejection_Layer4 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 4;
}

public class ThoughtWorker_LatexLayerRejection_Layer5 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 5;
}

/// <summary>Mild resonance (+3 mood) when wearer != producer, resonant, and 25% &lt;= assimilation &lt; 70%.</summary>
public class ThoughtWorker_LatexResonance_Mild : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(p);
        if (ctrl == null || !ctrl.cachedHasResonanceMild || ctrl.cachedHasResonanceStrong)
            return ThoughtState.Inactive;
        return ThoughtState.ActiveDefault;
    }
}

/// <summary>Strong resonance (+6 mood) when wearer != producer, resonant, and assimilation &gt;= 70%.</summary>
public class ThoughtWorker_LatexResonance_Strong : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(p);
        if (ctrl == null || !ctrl.cachedHasResonanceStrong)
            return ThoughtState.Inactive;
        return ThoughtState.ActiveDefault;
    }
}

/// <summary>
/// Skin assimilation >= 50% coupling:
/// stage 0 (+3) while wearing any latex apparel (tag BodyFluid_LatexApparel or Comp_LivingLatexSuit),
/// stage 1 (-3) while wearing non-latex clothing covering Torso or Legs with no latex apparel.
/// </summary>
public class ThoughtWorker_LatexSkinApparelPreference : ThoughtWorker
{
    public const string LatexApparelTag = "BodyFluid_LatexApparel";
    const float SkinThreshold = 0.50f;

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.health?.hediffSet == null || p.apparel?.WornApparel == null)
            return ThoughtState.Inactive;
        if (BodyFluidDefOf.BodyFluid_LatexPart_Skin == null)
            return ThoughtState.Inactive;

        Hediff skin = p.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_LatexPart_Skin);
        if (skin == null || skin.Severity < SkinThreshold)
            return ThoughtState.Inactive;

        List<Apparel> worn = p.apparel.WornApparel;
        bool wearingNonLatexBody = false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def?.apparel == null) continue;

            if (IsLatexApparel(ap))
                return ThoughtState.ActiveAtStage(0);

            if (!wearingNonLatexBody && CoversTorsoOrLegs(ap.def.apparel))
                wearingNonLatexBody = true;
        }

        return wearingNonLatexBody ? ThoughtState.ActiveAtStage(1) : ThoughtState.Inactive;
    }

    static bool IsLatexApparel(Apparel ap)
    {
        List<string> tags = ap.def.apparel.tags;
        if (tags != null && tags.Contains(LatexApparelTag))
            return true;
        return ap.TryGetComp<Comp_LivingLatexSuit>() != null;
    }

    static bool CoversTorsoOrLegs(ApparelProperties props)
    {
        List<BodyPartGroupDef> groups = props.bodyPartGroups;
        if (groups == null) return false;
        if (groups.Contains(BodyPartGroupDefOf.Torso) || groups.Contains(BodyPartGroupDefOf.Legs))
            return true;
        BodyPartGroupDef chest = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("ChestBPG");
        BodyPartGroupDef gen = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("GenitalsBPG");
        BodyPartGroupDef anus = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("AnusBPG");
        return (chest != null && groups.Contains(chest))
            || (gen != null && groups.Contains(gen))
            || (anus != null && groups.Contains(anus));
    }
}
