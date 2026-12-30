using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class CompProperties_DonorSemen : CompProperties
{
    public float decayPerDayRoom = 0.15f;
    public float decayPerDayChilled = 0.04f;
    public float decayPerDayFrozen = 0.01f;
    public float decayPerDayCryo = 0.0f;

    public CompProperties_DonorSemen() => compClass = typeof(Comp_DonorSemen);
}

/// <summary>供体快照 + 温度感知冷链活力衰减（支持新鲜精液 / 冻精管 / 双路线注射器）。</summary>
public class Comp_DonorSemen : ThingComp
{
    public enum ColdChainTier
    {
        Cryo,
        Frozen,
        Chilled,
        Room
    }

    public Pawn donor;
    public PawnKindDef donorKind;
    public float vitality = 1f;
    public int filledAtTick = -1;
    int lastDecayTick = -1;

    public CompProperties_DonorSemen Props => (CompProperties_DonorSemen)props;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref donor, "BodyFluid.DonorSemen.Donor", saveDestroyedThings: true);
        Scribe_Defs.Look(ref donorKind, "BodyFluid.DonorSemen.DonorKind");
        Scribe_Values.Look(ref vitality, "BodyFluid.DonorSemen.Vitality", 1f);
        Scribe_Values.Look(ref filledAtTick, "BodyFluid.DonorSemen.FilledTick", -1);
        Scribe_Values.Look(ref lastDecayTick, "BodyFluid.DonorSemen.LastDecayTick", -1);
    }

    public ColdChainTier GetColdChainTier(out float decayPerDay)
    {
        if (Building_CryoSemenBank.IsInActiveCryoBank(parent))
        {
            decayPerDay = Props.decayPerDayCryo;
            return ColdChainTier.Cryo;
        }
        float temp = 21f;
        try
        {
            if (parent != null)
                temp = parent.AmbientTemperature;
        }
        catch
        {
            temp = 21f;
        }

        if (temp <= 0f)
        {
            decayPerDay = Props.decayPerDayFrozen;
            return ColdChainTier.Frozen;
        }
        if (temp <= 10f)
        {
            decayPerDay = Props.decayPerDayChilled;
            return ColdChainTier.Chilled;
        }
        decayPerDay = Props.decayPerDayRoom;
        return ColdChainTier.Room;
    }

    void StepDecay()
    {
        if (vitality <= 0.001f || Find.TickManager == null) return;
        int now = Find.TickManager.TicksGame;
        if (lastDecayTick < 0)
        {
            lastDecayTick = filledAtTick >= 0 ? filledAtTick : now;
            if (now <= lastDecayTick) return;
        }
        int dt = now - lastDecayTick;
        if (dt <= 0) return;
        lastDecayTick = now;

        GetColdChainTier(out float ratePerDay);
        if (ratePerDay <= 0f) return;

        float delta = (dt / (float)GenDate.TicksPerDay) * ratePerDay;
        vitality = Mathf.Clamp(vitality - delta, 0.05f, 1f);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        StepDecay();
    }

    public float EffectiveVitality()
    {
        StepDecay();
        if (vitality <= 0.001f) return 0f;
        return Mathf.Clamp(vitality, 0.05f, 1f);
    }

    public override string CompInspectStringExtra()
    {
        string who = donor != null ? donor.LabelShort : donorKind?.label ?? "?";
        float eff = EffectiveVitality();
        ColdChainTier tier = GetColdChainTier(out float rate);
        string tierKey = tier switch
        {
            ColdChainTier.Cryo => "BodyFluid.DonorSemenColdTier.Cryo",
            ColdChainTier.Frozen => "BodyFluid.DonorSemenColdTier.Frozen",
            ColdChainTier.Chilled => "BodyFluid.DonorSemenColdTier.Chilled",
            _ => "BodyFluid.DonorSemenColdTier.Room"
        };
        string line = "BodyFluid.DonorSemenInspect".Translate(who, eff.ToStringPercent());
        string cold = tierKey.Translate((rate * 100f).ToString("F1"));
        return line + "\n" + cold;
    }

    public override bool AllowStackWith(Thing other)
    {
        if (other == null) return false;
        var o = other.TryGetComp<Comp_DonorSemen>();
        if (o == null) return false;
        return donor == o.donor && Mathf.Abs(EffectiveVitality() - o.EffectiveVitality()) <= 0.05f;
    }

    public override void PreAbsorbStack(Thing otherStack, int count)
    {
        base.PreAbsorbStack(otherStack, count);
        var o = otherStack?.TryGetComp<Comp_DonorSemen>();
        if (o == null || count <= 0) return;
        int curCount = Mathf.Max(0, parent?.stackCount ?? 0);
        int total = curCount + count;
        if (total <= 0) return;
        float v1 = EffectiveVitality();
        float v2 = o.EffectiveVitality();
        if (v1 <= 0.001f && v2 <= 0.001f)
            vitality = 0f;
        else
            vitality = (v1 * curCount + v2 * count) / total;
        lastDecayTick = Find.TickManager?.TicksGame ?? lastDecayTick;
    }

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        var other = piece?.TryGetComp<Comp_DonorSemen>();
        if (other == null) return;
        other.donor = donor;
        other.donorKind = donorKind;
        other.vitality = vitality;
        other.filledAtTick = filledAtTick;
        other.lastDecayTick = lastDecayTick;
    }
}
