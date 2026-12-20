using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelNippleVibrator : CompProperties
{
    public float suckStimulusPerRare = 0.006f;
    public float letdownStimulusMult = 0.14f;

    public CompProperties_ApparelNippleVibrator() => compClass = typeof(Comp_ApparelNippleVibrator);
}

/// <summary>乳头震动器：轻刺激与喷乳反射，不改池容量与基础产量。</summary>
public class Comp_ApparelNippleVibrator : ThingComp
{
    CompProperties_ApparelNippleVibrator Props => (CompProperties_ApparelNippleVibrator)props;

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        Pawn pawn = apparel.Wearer;
        if (pawn == null || !pawn.IsAdult() || !pawn.Spawned) return;

        MilkCumNippleJewelryHelper.DropS16Conflicts(pawn);

        var lact = pawn.LactatingHediffComp();
        if (lact == null) return;

        lact.NotifySuckStimulus(Props.suckStimulusPerRare);

        if (MilkCumSettings.enableLetdownReflex)
        {
            var entries = pawn.GetBreastPoolEntries();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    string key = entries[i].Key;
                    if (!string.IsNullOrEmpty(key))
                        lact.AddLetdownReflexStimulus(key, Props.letdownStimulusMult);
                }
            }
        }

        if (parent.IsHashIntervalTick(500) && lact.SuckStimulusLevel > 0.08f && pawn.Map != null && Rand.Chance(0.22f))
        {
            Vector3 pos = pawn.DrawPos + new Vector3(Rand.Range(-0.12f, 0.12f), 0f, Rand.Range(-0.06f, 0.14f));
            FleckMaker.ThrowAirPuffUp(pos, pawn.Map);
            if (Rand.Chance(0.15f))
                FleckMaker.ThrowAirPuffUp(pos + new Vector3(0.05f, 0f, 0.04f), pawn.Map);
        }
    }
}