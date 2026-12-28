using System;
using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// <see cref="XRayToolAnimDef"/> 缓存索引与零 GC 匹配器（取代硬编码 <c>XRayV2ThrustKind</c>）。
/// 支持按槽位 / Job / Hediff / 服饰 / RJW 器官标签 / 建筑 / 实时性交与泵吸状态筛选。
/// </summary>
internal static class XRayToolAnimRegistry
{
    static Dictionary<XRayToolAnimSlot, List<XRayToolAnimDef>> _bySlot;

    public static void ReloadAll() => _bySlot = null;

    static void EnsureIndex()
    {
        if (_bySlot != null) return;
        _bySlot = new Dictionary<XRayToolAnimSlot, List<XRayToolAnimDef>>();
        var all = DefDatabase<XRayToolAnimDef>.AllDefsListForReading;
        for (int i = 0; i < all.Count; i++)
        {
            XRayToolAnimDef def = all[i];
            if (def == null) continue;
            if (!_bySlot.TryGetValue(def.slot, out var list))
            {
                list = new List<XRayToolAnimDef>(4);
                _bySlot[def.slot] = list;
            }
            list.Add(def);
        }

        foreach (var kv in _bySlot)
        {
            kv.Value.Sort(static (a, b) =>
            {
                int sa = XRayToolAnimMatchMath.ComputeToolSpecificityScore(
                    a.jobDefNames is { Count: > 0 },
                    a.hediffDefNames is { Count: > 0 },
                    a.apparelDefNames is { Count: > 0 },
                    a.rjwPartTags is { Count: > 0 },
                    a.buildingDefNames is { Count: > 0 },
                    a.priority);
                int sb = XRayToolAnimMatchMath.ComputeToolSpecificityScore(
                    b.jobDefNames is { Count: > 0 },
                    b.hediffDefNames is { Count: > 0 },
                    b.apparelDefNames is { Count: > 0 },
                    b.rjwPartTags is { Count: > 0 },
                    b.buildingDefNames is { Count: > 0 },
                    b.priority);
                int cmp = sb.CompareTo(sa);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.defName, b.defName);
            });
        }
    }

    public static XRayToolAnimDef TryResolveActiveTool(
        Pawn pawn,
        XRayToolAnimSlot slot,
        bool isMale,
        in LiveSexXRayState sexState,
        bool hasLiveSex,
        bool isPregnantOrLargeWomb)
    {
        if (pawn == null) return null;
        EnsureIndex();
        if (!_bySlot.TryGetValue(slot, out var list) || list.Count == 0)
            return null;

        bool hasVagVib = slot is XRayToolAnimSlot.Vaginal or XRayToolAnimSlot.Uterine && HasWornVaginalVibrator(pawn);
        bool hasBreastPump = slot == XRayToolAnimSlot.Mammary && IsAnyBreastPumpActive(pawn);

        for (int i = 0; i < list.Count; i++)
        {
            XRayToolAnimDef def = list[i];
            if (def.blockDuringPregnancy && isPregnantOrLargeWomb)
                continue;
            if (!XRayOverlayMatchMath.MatchesSex(def.sexFilter, isMale))
                continue;

            bool hasAnySemantic = def.matchLiveVaginalSex || def.matchLiveAnalSex || def.matchMachineSex
                || def.matchVaginalVibrator || def.matchBreastPump;
            bool hasAnyList = (def.jobDefNames is { Count: > 0 })
                || (def.hediffDefNames is { Count: > 0 })
                || (def.apparelDefNames is { Count: > 0 })
                || (def.rjwPartTags is { Count: > 0 })
                || (def.buildingDefNames is { Count: > 0 });

            if (!hasAnySemantic && !hasAnyList)
                continue;

            if (hasAnySemantic)
            {
                bool semanticHit =
                    (def.matchLiveVaginalSex && hasLiveSex && sexState.IsVaginal)
                    || (def.matchLiveAnalSex && hasLiveSex && sexState.IsAnal)
                    || (def.matchMachineSex && hasLiveSex && sexState.IsMachine)
                    || (def.matchVaginalVibrator && hasVagVib)
                    || (def.matchBreastPump && hasBreastPump);
                if (!semanticHit)
                    continue;
            }

            if (def.jobDefNames is { Count: > 0 }
                && !XRayOverlayRegistry.MatchesPatternList(def.jobDefNames, pawn.CurJobDef?.defName))
                continue;

            if (def.buildingDefNames is { Count: > 0 }
                && !XRayOverlayRegistry.MatchesActiveBuilding(pawn, def.buildingDefNames))
                continue;

            if (def.apparelDefNames is { Count: > 0 } && !HasAnyMatchingApparel(pawn, def.apparelDefNames))
                continue;

            if (def.hediffDefNames is { Count: > 0 } && !HasAnyMatchingHediff(pawn, def.hediffDefNames))
                continue;

            if (def.rjwPartTags is { Count: > 0 } && !HasAnyMatchingRjwTag(pawn, def.rjwPartTags))
                continue;

            return def;
        }
        return null;
    }

    static bool HasAnyMatchingApparel(Pawn pawn, List<string> patterns)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            string dn = worn[i]?.def?.defName;
            if (dn != null && XRayOverlayRegistry.MatchesPatternList(patterns, dn))
                return true;
        }
        return false;
    }

    static bool HasAnyMatchingHediff(Pawn pawn, List<string> patterns)
    {
        var list = pawn?.health?.hediffSet?.hediffs;
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            string dn = list[i]?.def?.defName;
            if (dn != null && XRayOverlayRegistry.MatchesPatternList(patterns, dn))
                return true;
        }
        return false;
    }

    static bool HasAnyMatchingRjwTag(Pawn pawn, List<string> patterns)
    {
        if (PawnHasMatchingRjwTag(pawn, patterns))
            return true;
        if (pawn?.jobs?.curDriver is JobDriver_Sex sexDriver && sexDriver.Partner is Pawn partner && partner != pawn)
            return PawnHasMatchingRjwTag(partner, patterns);
        return false;
    }

    static bool PawnHasMatchingRjwTag(Pawn target, List<string> patterns)
    {
        if (target == null) return false;
        try
        {
            var list = Genital_Helper.get_AllPartsHediffList(target);
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                Hediff h = list[i];
                if (h == null) continue;
                if (h.def?.defName != null && XRayOverlayRegistry.MatchesPatternList(patterns, h.def.defName))
                    return true;
                if (h is ISexPartHediff sph && sph.Def?.partTags != null)
                {
                    var tags = sph.Def.partTags;
                    for (int t = 0; t < tags.Count; t++)
                    {
                        if (XRayOverlayRegistry.MatchesPatternList(patterns, tags[t]))
                            return true;
                    }
                }
            }
        }
        catch { }
        return false;
    }

    static bool HasWornVaginalVibrator(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i]?.TryGetComp<Comp_VibratorPhysiology>() is { props: CompProperties_VibratorPhysiology vpp }
                && vpp.lubricationBoost > 0f && !vpp.plugAnus)
                return true;
        }
        return false;
    }

    static bool IsAnyBreastPumpActive(Pawn pawn)
    {
        var portable = Comp_PortableBreastPump.GetWornBreastPump(pawn)?.TryGetComp<Comp_PortableBreastPump>();
        if (portable != null && portable.AutoPump) return true;
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        return nano != null && nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts;
    }
}
