using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_DonorSemen : CompProperties
{
    public CompProperties_DonorSemen() => compClass = typeof(Comp_DonorSemen);
}

/// <summary>供体快照 + 活力；仅成人授精管。</summary>
public class Comp_DonorSemen : ThingComp
{
    public Pawn donor;
    public PawnKindDef donorKind;
    public float vitality = 1f;
    public int filledAtTick = -1;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref donor, "MilkCum.DonorSemen.Donor", saveDestroyedThings: true);
        Scribe_Defs.Look(ref donorKind, "MilkCum.DonorSemen.DonorKind");
        Scribe_Values.Look(ref vitality, "MilkCum.DonorSemen.Vitality", 1f);
        Scribe_Values.Look(ref filledAtTick, "MilkCum.DonorSemen.FilledTick", -1);
    }

    public float EffectiveVitality()
    {
        if (vitality <= 0.001f) return 0f;
        if (filledAtTick < 0 || Find.TickManager == null) return vitality;
        float days = (Find.TickManager.TicksGame - filledAtTick) / 60000f;
        float decay = Mathf.Clamp01(days * 0.08f);
        return Mathf.Clamp(vitality * (1f - decay), 0.05f, 1f);
    }

    public override string CompInspectStringExtra()
    {
        string who = donor != null ? donor.LabelShort : donorKind?.label ?? "?";
        return "MilkCum.DonorSemenInspect".Translate(who, EffectiveVitality().ToStringPercent());
    }

    public override bool AllowStackWith(Thing other)
    {
        if (other == null) return false;
        var o = other.TryGetComp<Comp_DonorSemen>();
        if (o == null) return false;
        return donor == o.donor && Mathf.Abs(vitality - o.vitality) <= 0.05f;
    }
}