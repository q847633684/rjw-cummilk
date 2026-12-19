using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

public class DefModExtension_LatexBed : DefModExtension
{
    public int poweredHealPerRareTick = 2;
    public int unpoweredHealPerRareTick = 1;
    public int restedDurationTicks = 15000;
    public int muggyDurationTicks = 10000;
}

/// <summary>
/// Active latex nursing bed (Single 1x2 and Double 2x2).
/// Pauses active suit decay during sleep (wired via LatexAssimilationSystem.ShouldPauseSuitDecay),
/// gently restores HP on damaged active latex suits, gives comfort to skin-assimilated or latex-clad sleepers
/// (mild mugginess to bare unassimilated pawns), and provides surgical bonus via XML statOffsets.
/// Never advances deep assimilation.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexBed : Building_Bed
{
    DefModExtension_LatexBed BedExt => def.GetModExtension<DefModExtension_LatexBed>();
    static readonly Texture2D TexBed1Membrane = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed1_Membrane", false);
    static readonly Texture2D TexBed2Ready = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Ready", false);
    static readonly Texture2D TexBed2Sealed = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Sealed", false);
    static readonly Texture2D TexBed2Unpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Unpowered", false);

    CompPowerTrader powerComp;

    public bool IsDouble => def.size.x >= 2 || def.size.z >= 2;
    public bool IsPowered => powerComp == null || powerComp.PowerOn;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        base.DrawAt(drawLoc, flip);

        Texture2D overlay = SelectMembraneTexture();
        if (overlay == null) return;

        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(def.size.x, def.size.z);
        LatexCommonUtil.DrawLayerRotated(overlay, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.01f, size, Rotation.AsQuat);
    }

    Texture2D SelectMembraneTexture()
    {
        if (!IsDouble)
            return TexBed1Membrane;
        if (!IsPowered)
            return TexBed2Unpowered ?? TexBed2Ready;
        return AnyOccupants ? (TexBed2Sealed ?? TexBed2Ready) : TexBed2Ready;
    }

    public override void TickRare()
    {
        base.TickRare();
        if (!Spawned || !AnyOccupants) return;

        int healAmount = IsPowered ? (BedExt?.poweredHealPerRareTick ?? 2) : (BedExt?.unpoweredHealPerRareTick ?? 1);
        int restedTicks = BedExt?.restedDurationTicks ?? 15000;
        int muggyTicks = BedExt?.muggyDurationTicks ?? 10000;
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            if (sleeper == null || sleeper.Dead || sleeper.Destroyed) continue;

            LatexCommonUtil.RepairActiveSuitsFree(sleeper, healAmount, out bool hasLatexSuit);

            float skinSev = GetSkinSeverity(sleeper);
            bool hasAnyLatexApparel = hasLatexSuit || LatexCommonUtil.HasAnyLatexApparelTag(sleeper);

            if (hasLatexSuit || skinSev >= 0.50f)
            {
                LatexCommonUtil.ApplyTimedHediff(sleeper, MilkCumDefOf.MilkCum_LatexBedRested, restedTicks);
                LatexCommonUtil.RemoveHediff(sleeper, MilkCumDefOf.MilkCum_LatexBedMuggy);
            }
            else if (skinSev < 0.25f && !hasAnyLatexApparel)
            {
                LatexCommonUtil.ApplyTimedHediff(sleeper, MilkCumDefOf.MilkCum_LatexBedMuggy, muggyTicks);
            }
        }
    }

    static float GetSkinSeverity(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || MilkCumDefOf.MilkCum_LatexPart_Skin == null)
            return 0f;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexPart_Skin);
        return h?.Severity ?? 0f;
    }
}
