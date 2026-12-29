using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class DefModExtension_LatexBed : DefModExtension
{
    public int poweredHealPerRareTick = 2;
    public int unpoweredHealPerRareTick = 1;
    public int restedDurationTicks = 15000;
    public int muggyDurationTicks = 10000;
    public float pumpRateMultiplier = 1.25f;
    public float dualPumpRateMultiplier = 1.35f;
    public bool autoCloseNanoSuitOnSleep = true;
}

/// <summary>
/// Active latex nursing bed (Single 1x2 and Double 2x2) with optional vacuum restraint mode.
/// Pauses active suit decay during sleep, restores HP on damaged active latex suits (1.5x when
/// mutually bound partners share proximity/bed), auto-wraps unlocked nano suits on sleep,
/// couples with built-in pumps (1.25x / 1.35x dual), and locks sleepers wearing locked nano suits
/// inside vacuum restraint mode until released with a matching key.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexBed : Building_Bed
{
    DefModExtension_LatexBed BedExt => def.GetModExtension<DefModExtension_LatexBed>();
    static readonly Texture2D TexBed1Membrane = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed1_Membrane", false);
    static readonly Texture2D TexBed2Ready = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Ready", false);
    static readonly Texture2D TexBed2Sealed = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Sealed", false);
    static readonly Texture2D TexBed2Unpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Unpowered", false);
    static readonly Texture2D VacuumIcon = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed1", false) ?? BaseContent.BadTex;

    CompPowerTrader powerComp;
    public bool vacuumRestraintMode;

    public bool IsDouble => def.size.x >= 2 || def.size.z >= 2;
    public bool IsPowered => BodyFluid.Lactation.BuildingPowerUtility.IsPowered(this);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref vacuumRestraintMode, "BodyFluid.LatexBedVacuumMode", false);
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            if (sleeper != null)
                LatexCommonUtil.RemoveHediff(sleeper, BodyFluidDefOf.BodyFluid_Hediff_LatexVacuumBed);
        }
        base.DeSpawn(mode);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        if (Faction != Faction.OfPlayer) yield break;

        yield return new Command_Toggle
        {
            defaultLabel = "BodyFluid.LatexBed.VacuumToggle".Translate(),
            defaultDesc = "BodyFluid.LatexBed.VacuumToggleDesc".Translate(),
            icon = VacuumIcon,
            isActive = () => vacuumRestraintMode,
            toggleAction = ToggleVacuumMode
        };
    }

    void ToggleVacuumMode()
    {
        if (!vacuumRestraintMode)
        {
            vacuumRestraintMode = true;
            RefreshVacuumHediffs();
            return;
        }

        if (HasLockedNanoOccupant() && !CanSelectedOrOccupantUnlockBed())
        {
            Messages.Message("BodyFluid.LatexBed.VacuumNeedKey".Translate(), this, MessageTypeDefOf.RejectInput, false);
            return;
        }

        vacuumRestraintMode = false;
        RefreshVacuumHediffs();
    }

    bool HasLockedNanoOccupant()
    {
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(sleeper);
            if (nano != null && nano.IsHololocked)
                return true;
        }
        return false;
    }

    bool CanSelectedOrOccupantUnlockBed()
    {
        int slots = SleepingSlotsCount;
        var selected = Find.Selector?.SelectedPawns;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(sleeper);
            if (nano == null || !nano.IsHololocked)
                continue;
            bool ok = BodyFluid.Lactation.AccessPolicy.Evaluate(new BodyFluid.Lactation.AccessRequest
            {
                Actor = sleeper,
                Target = sleeper,
                TargetPorts = BodyFluid.Data.UnifiedBodyPort.All,
                Intent = BodyFluid.Data.AccessIntent.Configure
            }).Allowed;
            if (!ok && selected != null)
            {
                for (int j = 0; j < selected.Count; j++)
                {
                    Pawn sel = selected[j];
                    if (sel == null) continue;
                    if (BodyFluid.Lactation.AccessPolicy.Evaluate(new BodyFluid.Lactation.AccessRequest
                    {
                        Actor = sel,
                        Target = sleeper,
                        TargetPorts = BodyFluid.Data.UnifiedBodyPort.All,
                        Intent = BodyFluid.Data.AccessIntent.Configure
                    }).Allowed)
                    {
                        ok = true;
                        break;
                    }
                }
            }
            if (!ok) return false;
        }
        return true;
    }

    public bool HasDualWrappedNanoSleepers()
    {
        int wrapped = 0;
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            if (sleeper == null || sleeper.Dead) continue;
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(sleeper);
            if (nano != null && nano.BodyForm == NanoBodyForm.Suit)
                wrapped++;
        }
        return wrapped >= 2;
    }

    public static float GetVacuumPumpRateMultiplier(Pawn pawn)
    {
        if (pawn?.CurrentBed() is not Building_LatexBed bed || !bed.IsPowered)
            return 1f;
        HediffDef def = BodyFluidDefOf.BodyFluid_Hediff_LatexVacuumBed;
        if (def == null || pawn.health?.hediffSet == null) return 1f;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (h == null || h.Severity < 0.40f) return 1f;
        DefModExtension_LatexBed ext = bed.BedExt;
        return bed.HasDualWrappedNanoSleepers()
            ? (ext?.dualPumpRateMultiplier ?? 1.35f)
            : (ext?.pumpRateMultiplier ?? 1.25f);
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        base.DrawAt(drawLoc, flip);

        Texture2D overlay = SelectMembraneTexture();
        if (overlay == null) return;

        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(def.size.x, def.size.z);
        float alt = AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.01f;
        if (IsPowered && vacuumRestraintMode && AnyOccupants)
            LatexCommonUtil.DrawLayerRotated(overlay, drawLoc, alt, size, Rotation.AsQuat, new Color(0.86f, 0.94f, 1.0f, 0.95f));
        else
            LatexCommonUtil.DrawLayerRotated(overlay, drawLoc, alt, size, Rotation.AsQuat);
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

        int baseHeal = IsPowered ? (BedExt?.poweredHealPerRareTick ?? 2) : (BedExt?.unpoweredHealPerRareTick ?? 1);
        int restedTicks = BedExt?.restedDurationTicks ?? 15000;
        int muggyTicks = BedExt?.muggyDurationTicks ?? 10000;
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            if (sleeper == null || sleeper.Dead || sleeper.Destroyed) continue;

            int healAmount = baseHeal;
            LatexResonanceStatus res = LatexDualResonanceHelper.GetResonanceStatus(sleeper);
            if (res.IsMutual && res.InRange && !sleeper.Drafted && res.Partner?.Drafted != true)
                healAmount = Mathf.RoundToInt(baseHeal * 1.5f);

            LatexCommonUtil.RepairActiveSuitsFree(sleeper, healAmount, out bool hasLatexSuit);

            float skinSev = GetSkinSeverity(sleeper);
            bool hasAnyLatexApparel = hasLatexSuit || LatexCommonUtil.HasAnyLatexApparelTag(sleeper);

            if (hasLatexSuit || skinSev >= 0.50f)
            {
                LatexCommonUtil.ApplyTimedHediff(sleeper, BodyFluidDefOf.BodyFluid_LatexBedRested, restedTicks);
                LatexCommonUtil.RemoveHediff(sleeper, BodyFluidDefOf.BodyFluid_LatexBedMuggy);
            }
            else if (skinSev < 0.25f && !hasAnyLatexApparel)
            {
                LatexCommonUtil.ApplyTimedHediff(sleeper, BodyFluidDefOf.BodyFluid_LatexBedMuggy, muggyTicks);
            }
        }

        RefreshVacuumHediffs();
    }

    void RefreshVacuumHediffs()
    {
        HediffDef vacDef = BodyFluidDefOf.BodyFluid_Hediff_LatexVacuumBed;
        if (vacDef == null) return;
        bool autoClose = BedExt?.autoCloseNanoSuitOnSleep ?? true;
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            if (sleeper == null || sleeper.Dead || sleeper.Destroyed || sleeper.health?.hediffSet == null)
                continue;

            float targetSev = 0.15f;
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(sleeper);
            if (nano != null)
            {
                if (autoClose
                    && !nano.IsHololocked
                    && nano.BodyForm != NanoBodyForm.Suit
                    && !NanoBodysuitUtility.IsBodyNeedActive(sleeper)
                    && !NanoBodysuitUtility.IsMouthNeedActive(sleeper))
                {
                    nano.SetBodyForm(NanoBodyForm.Suit, ai: true);
                }

                if (nano.BodyForm == NanoBodyForm.Suit)
                {
                    bool locked = nano.IsHololocked;
                    targetSev = (IsPowered && vacuumRestraintMode && locked) ? 0.90f : 0.50f;
                }
            }

            Hediff h = sleeper.health.hediffSet.GetFirstHediffOfDef(vacDef)
                ?? sleeper.health.AddHediff(vacDef);
            if (h != null)
                h.Severity = targetSev;
        }
    }

    static float GetSkinSeverity(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || BodyFluidDefOf.BodyFluid_LatexPart_Skin == null)
            return 0f;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_LatexPart_Skin);
        return h?.Severity ?? 0f;
    }
}
