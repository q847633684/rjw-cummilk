using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using rjw;
using rjwex;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>S16 / 乳头震动器开启时：保守维持增产 hediff 或轻量喷乳刺激（不含纯肛震动）。</summary>
public static class VibratorPhysiologyMaintainHelper
{
    static readonly List<BreastPoolEntry> NipplePoolScratch = new(8);

    const float MammariesFloor = 0.35f;
    const float CowpersFloor = 0.38f;
    const float LubricatedFloor = 0.22f;
    const float NippleSuckPerRare = 0.0035f;
    const float NippleLetdownMult = 0.08f;

    public static void TickFromHediffApparel(Pawn pawn, HediffDef linkedHediff)
    {
        if (pawn == null || linkedHediff == null) return;
        switch (linkedHediff.defName)
        {
            case "S16VibratorIIIIHed":
                TickNippleMaintain(pawn);
                break;
            case "S16VibratorHed":
            case "S16VibratorIHed":
            case "S16VibratorDoubleHed":
            case "S16VibratorIIHed":
            case "S16VibratorIIIHed":
                TickGenitalMaintainLegacy(pawn);
                break;
        }
    }

    public static void TickFromComp(Pawn pawn, CompProperties_VibratorPhysiology props)
    {
        if (pawn == null || props == null) return;
        if (props.mammaryBoost > 0.001f)
            TickNippleMaintain(pawn, props.mammaryBoost);
        float lub = props.lubricationBoost;
        float prostate = props.prostateBoost;
        if (lub > 0.001f || prostate > 0.001f || props.plugAnus)
            TickGenitalFromComp(pawn, lub, prostate, props.plugAnus);
    }

    public static void TickNippleMaintain(Pawn pawn, float mammaryFloor = MammariesFloor)
    {
        if (pawn == null || !pawn.IsAdult()) return;

        var lact = pawn.LactatingHediffComp();
        if (lact != null)
        {
            lact.NotifySuckStimulus(NippleSuckPerRare);
            if (MilkCumSettings.enableLetdownReflex)
            {
                pawn.GetBreastPoolEntries(NipplePoolScratch);
                var entries = NipplePoolScratch;
                if (entries != null)
                {
                    for (int i = 0; i < entries.Count; i++)
                    {
                        string key = entries[i].Key;
                        if (!string.IsNullOrEmpty(key))
                            lact.AddLetdownReflexStimulus(key, NippleLetdownMult);
                    }
                }
            }
        }

        if (pawn.IsLactating() && MilkCumDefOf.Cumpilation_ActiveMammaries != null
            && pawn.health.hediffSet.HasHediff(MilkCumDefOf.Cumpilation_ActiveMammaries))
            SyncSeverityFloor(pawn, MilkCumDefOf.Cumpilation_ActiveMammaries, mammaryFloor, pawn.GetBreastOrChestPart());
    }

    static void TickGenitalMaintainLegacy(Pawn pawn) => TickGenitalFromComp(pawn, CowpersFloor, CowpersFloor, false);

    static void TickGenitalFromComp(Pawn pawn, float lubricationBoost, float prostateBoost, bool plugAnus)
    {
        if (pawn == null || !pawn.IsAdult()) return;
        bool hasPenis = false;
        try
        {
            hasPenis = Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn);
        }
        catch { }

        float sensMult = ResolveAnatomySensitivityScale(pawn, hasPenis);
        BodyPartRecord genPart = pawn.GetGenitalsPart();
        if (hasPenis && prostateBoost > 0.001f)
        {
            float floor = Mathf.Max(CowpersFloor, prostateBoost) * sensMult;
            SyncSeverityFloor(pawn, MilkCumDefOf.Cumpilation_ActiveCowpersGland, Mathf.Clamp01(floor), genPart);
        }

        if (lubricationBoost > 0.001f)
        {
            float lubFloor = Mathf.Max(LubricatedFloor, lubricationBoost) * sensMult;
            SyncSeverityFloor(pawn, MilkCumDefOf.MilkCum_Lubricated, Mathf.Clamp01(lubFloor), genPart);
        }

        if (plugAnus)
            TryMaintainPlugged(pawn);
    }

    static float ResolveAnatomySensitivityScale(Pawn pawn, bool hasPenis)
    {
        var anat = pawn?.GetAnatomyComp();
        if (anat == null || !anat.HasActiveNodes) return 1f;
        var node = hasPenis
            ? anat.GetNode("MilkCum_Node_Prostate")
            : (anat.GetNode("MilkCum_Node_Clitoris") ?? anat.GetNode("MilkCum_Node_Vagina"));
        float sens = node?.Def?.sensitivity ?? 1f;
        return Mathf.Clamp(sens, 0.5f, 2.0f);
    }

    static void TryMaintainPlugged(Pawn pawn)
    {
        HediffDef plugged = PluggedHediffUtil.Def;
        if (plugged == null || pawn?.health?.hediffSet == null) return;
        if (pawn.health.hediffSet.HasHediff(plugged)) return;
        BodyPartRecord anus = null;
        try
        {
            foreach (Hediff h in Genital_Helper.get_AllPartsHediffList(pawn))
            {
                if (Genital_Helper.is_anus(h))
                {
                    anus = h.Part;
                    break;
                }
            }
        }
        catch { }
        if (anus == null) return;
        Hediff h2 = HediffMaker.MakeHediff(plugged, pawn, anus);
        h2.Severity = 0.15f;
        pawn.health.AddHediff(h2);
    }

    static void SyncSeverityFloor(Pawn pawn, HediffDef def, float floor, BodyPartRecord part)
    {
        if (def == null || pawn?.health?.hediffSet == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing != null)
        {
            if (existing.Severity < floor)
                existing.Severity = floor;
            return;
        }
        if (part == null && def != MilkCumDefOf.MilkCum_Lubricated) return;
        Hediff h = HediffMaker.MakeHediff(def, pawn, part);
        h.Severity = floor;
        pawn.health.AddHediff(h);
    }
}