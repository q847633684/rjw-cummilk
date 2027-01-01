using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using BodyFluid.Gear;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;

namespace BodyFluid.Latex;

public enum NanoBodyForm : byte
{
    None = 0,
    Suit = 1,
    Robe = 2,
    Harness = 3
}

public enum NanoHoodForm : byte
{
    None = 0,
    Hood = 1,
    Cat = 2,
    Glory = 3
}

public enum NanoVisualStyle : byte
{
    Base = 0,
    Transparent = 1,
    Obsidian = 2,
    Invisible = 3
}

public enum NanoPumpMode : byte
{
    Off = 0,
    Gentle = 1,
    Basic = 2,
    Strong = 3
}

public enum NanoBodysuitQueryPart : byte
{
    Default = 0,
    Breasts = 1,
    Genitals = 2,
    Bladder = 3,
    Anus = 4,
}

/// <summary>纳米衣形态、包裹和开口回退。见协同目录设计书。</summary>
public static class NanoBodysuitUtility
{
    public const int SwitchCooldownTicks = 600;

    static readonly string[] BodyNeedJobs =
    {
        "JoinInBed",
        "GettinLoved",
        "GettinRaped",
        "GettinBred",
        "RapeComfortPawn",
        "RapeEnemy",
        "RandomRape",
        "Quickie",
        "GettingQuickie",
        "RJW_Masturbate",
        "Bestiality",
        "BestialityForFemale",
        "WhoreIsServingVisitors",
        "RJW_Knotted",
        "UseToilet",
        "UseToiletUrgent"
    };

    static readonly string[] ToiletNeedJobs =
    {
        "UseToilet",
        "UseToiletUrgent"
    };

    public static bool IsNanoSuit(Thing thing)
        => thing?.def != null
            && (thing.def == BodyFluidDefOf.BodyFluid_NanoBodysuit
                || thing.TryGetComp<Comp_NanoBodysuit>() != null);

    public static Comp_NanoBodysuit GetWornComp(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;
        Comp_NanoBodysuit full = null;
        Comp_NanoBodysuit any = null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            Comp_NanoBodysuit comp = a?.TryGetComp<Comp_NanoBodysuit>();
            if (comp == null) continue;
            if (IsFullBodyNanoApparel(a.def)) full = comp;
            else if (any == null && HasBodyNanoRole(comp)) any = comp;
        }
        return full ?? any;
    }

    static bool HasBodyNanoRole(Comp_NanoBodysuit comp)
    {
        if (comp == null) return false;
        if (comp.IsFullBodyMorph) return true;
        if (IsUpperPieceNano(comp.Suit?.def) || IsLowerPieceNano(comp.Suit?.def)) return true;
        return comp.HasOpeningCapability(NanoOpeningFlags.Breasts)
            || comp.HasOpeningCapability(NanoOpeningFlags.Genitals)
            || comp.HasOpeningCapability(NanoOpeningFlags.Urethra)
            || comp.HasOpeningCapability(NanoOpeningFlags.Anus);
    }

    public static Comp_NanoBodysuit GetWornCompForPart(Pawn pawn, NanoBodysuitQueryPart part)
    {
        if (part == NanoBodysuitQueryPart.Default) return GetWornComp(pawn);
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;

        Comp_NanoBodysuit full = null;
        Comp_NanoBodysuit upper = null;
        Comp_NanoBodysuit lower = null;
        Comp_NanoBodysuit nonPieceFallback = null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            Comp_NanoBodysuit comp = a?.TryGetComp<Comp_NanoBodysuit>();
            if (comp == null) continue;
            if (IsFullBodyNanoApparel(a.def))
                full = comp;
            else if (IsUpperPieceNano(a.def))
                upper = comp;
            else if (IsLowerPieceNano(a.def))
                lower = comp;
            else if (HasBodyNanoRole(comp))
                nonPieceFallback ??= comp;
        }

        if (full != null) return full;
        return part switch
        {
            NanoBodysuitQueryPart.Breasts => upper ?? nonPieceFallback,
            NanoBodysuitQueryPart.Genitals or NanoBodysuitQueryPart.Bladder or NanoBodysuitQueryPart.Anus => lower ?? nonPieceFallback,
            _ => GetWornComp(pawn),
        };
    }

    internal static bool IsFullBodyNanoApparel(ThingDef def)
    {
        if (def == null) return false;
        if (NanoApparelCoverage.IsFamilyDef(def)) return true;
        var props = def.GetCompProperties<CompProperties_NanoBodysuit>();
        if (props != null && props.pieceScope != BodyFluid.Data.NanoPieceScope.Auto)
            return props.pieceScope == BodyFluid.Data.NanoPieceScope.FullBody;
        string n = def.defName;
        if (n == "BodyFluid_NanoBodysuit" || n == "BodyFluid_CyberBitchSuit" || n == "RDF_PetSuit") return true;
        if (n.StartsWith("LL_LivingLatex") && n.Contains("Catsuit")) return true;
        if (n == "BodyFluid_NanoSuit" || n == "BodyFluid_NanoRobe" || n == "RDF_Dollsuit") return true;
        return false;
    }

    internal static bool IsUpperPieceNano(ThingDef def)
    {
        if (def == null) return false;
        var props = def.GetCompProperties<CompProperties_NanoBodysuit>();
        if (props != null && props.pieceScope != BodyFluid.Data.NanoPieceScope.Auto)
            return props.pieceScope == BodyFluid.Data.NanoPieceScope.Upper;
        string n = def.defName;
        return n.Contains("LivingLatexBra") || n == "RDF_LatexBra";
    }

    internal static bool IsLowerPieceNano(ThingDef def)
    {
        if (def == null) return false;
        var props = def.GetCompProperties<CompProperties_NanoBodysuit>();
        if (props != null && props.pieceScope != BodyFluid.Data.NanoPieceScope.Auto)
            return props.pieceScope == BodyFluid.Data.NanoPieceScope.Lower;
        string n = def.defName;
        return n.Contains("LivingLatexUnderwear") || n == "RDF_Underwear";
    }

    public static bool MouthCovered(Pawn pawn)
    {
        Comp_NanoBodysuit comp = GetWornComp(pawn);
        return comp != null && comp.MouthCovered;
    }

    public static bool HasDedicatedBreastPump(Pawn pawn, Apparel except)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a == null || a == except) continue;
            if (a.TryGetComp<Comp_PortableBreastPump>() != null && !IsNanoSuit(a))
                return true;
        }
        return false;
    }

    public static bool HasDedicatedGenitalPump(Pawn pawn, Apparel except)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a == null || a == except || IsNanoSuit(a)) continue;
            if (Comp_PortableGenitalPumpBase.GetCompOn(a, pawn) != null)
                return true;
        }
        return false;
    }

    public static bool NanoPumpShouldRun(Apparel apparel, bool breast)
    {
        if (!IsNanoSuit(apparel)) return true;
        Comp_NanoBodysuit nano = apparel.TryGetComp<Comp_NanoBodysuit>();
        if (nano == null || !nano.IsBodyLayerActive) return false;
        bool hasCap = breast
            ? nano.HasPumpCapability(NanoPumpFlags.Breast)
            : (nano.HasPumpCapability(NanoPumpFlags.Cum) || nano.HasPumpCapability(NanoPumpFlags.Vagina));
        if (!hasCap) return false;
        if (breast)
        {
            if (nano.OpenBreasts || nano.BreastPumpMode == NanoPumpMode.Off) return false;
        }
        else
        {
            if (nano.OpenGenitals || nano.GenitalPumpMode == NanoPumpMode.Off) return false;
        }
        Pawn wearer = apparel.Wearer;
        if (wearer == null) return false;
        return breast
            ? !HasDedicatedBreastPump(wearer, apparel)
            : !HasDedicatedGenitalPump(wearer, apparel);
    }

    /// <summary>工单开始时调用。按子锁决定是否自动局部开口或切换形态。</summary>
    public static bool TryOpenBodyForAccess(Pawn wearer, out string failKey)
        => TryOpenBodyForAccess(wearer, null, out failKey);

    public static bool TryOpenBodyForAccess(Pawn wearer, JobDef need, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = IsBreastNeedJob(need)
            ? GetWornCompForPart(wearer, NanoBodysuitQueryPart.Breasts)
            : (IsToiletNeedJob(need) || IsBodyNeedJob(need)
                ? GetWornCompForPart(wearer, NanoBodysuitQueryPart.Genitals)
                : GetWornComp(wearer));
        if (comp == null || !comp.IsBodyLayerActive) return true;
        if (IsBreastNeedJob(need))
        {
            if (!comp.HasOpeningCapability(NanoOpeningFlags.Breasts) || comp.OpenBreasts) return true;
            if (comp.BreastsLocked)
            {
                failKey = "BodyFluid.NanoSuitBodyLocked";
                return false;
            }
            return comp.SetOpening(breasts: true, ai: true);
        }
        if (IsToiletNeedJob(need) || IsBodyNeedJob(need))
        {
            bool needGen = comp.HasOpeningCapability(NanoOpeningFlags.Genitals) && !comp.OpenGenitals;
            bool needAnus = comp.HasOpeningCapability(NanoOpeningFlags.Anus) && !comp.OpenAnus;
            if (!needGen && !needAnus) return true;
            // 私处/后庭开口忽略整衣主锁；仅看部位锁
            if ((needGen && comp.GenitalsLocked) || (needAnus && comp.AnusLocked))
            {
                failKey = "BodyFluid.NanoSuitBodyLocked";
                return false;
            }
            return comp.SetOpening(
                genitals: needGen ? true : (bool?)null,
                anus: needAnus ? true : (bool?)null,
                ai: true);
        }
        return TryOpenBodyForAccess(wearer, AiBodyOpenForm(need), out failKey);
    }

    public static bool TryOpenBodyForAccess(Pawn wearer, NanoBodyForm openAs, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || !comp.IsFullBodyMorph || (comp.BodyForm == NanoBodyForm.None && !comp.RobeWorn)) return true;
        if (comp.FormLocked || (openAs == NanoBodyForm.None && comp.AnyBodyPartLocked))
        {
            failKey = "BodyFluid.NanoSuitBodyLocked";
            return false;
        }
        if (openAs == NanoBodyForm.Suit || openAs == NanoBodyForm.Robe)
            return true;
        return comp.SetBodyForm(openAs, ai: true);
    }

    /// <summary>工单或社交开始时调用。未上锁则换到露嘴或不戴。查询路径不要调用。</summary>
    public static bool TryOpenMouth(Pawn pawn)
        => TryOpenMouth(pawn, null);

    public static bool TryOpenMouth(Pawn pawn, JobDef need)
    {
        Comp_NanoBodysuit comp = GetWornComp(pawn);
        if (comp == null || !comp.MouthCovered) return true;
        if (comp.HoodLocked) return false;
        return comp.SetHoodForm(AiHoodOpenForm(need), ai: true);
    }

    internal static bool NeedsExternalMouthBridge(JobDef def) => IsMouthNeedJob(def);
    internal static bool NeedsExternalToiletBridge(JobDef def) => IsToiletNeedJob(def);
    internal static bool NeedsExternalBodyBridge(JobDef def) => Matches(def, BodyNeedJobs);

    static NanoBodyForm AiBodyOpenForm(JobDef need)
    {
        if (IsToiletNeedJob(need)) return NanoBodyForm.None;
        if (IsBreastNeedJob(need)) return NanoBodyForm.Suit;
        if (IsBodyNeedJob(need)) return NanoBodyForm.Harness;
        return NanoBodyForm.Suit;
    }

    static NanoHoodForm AiHoodOpenForm(JobDef need)
    {
        if (need == null || need == BodyFluidDefOf.BodyFluid_ComfortLactatingPartner)
            return NanoHoodForm.Glory;
        if (IsMouthNeedJob(need)) return NanoHoodForm.None;
        return NanoHoodForm.Glory;
    }

    static bool IsActorBreastNeedJob(JobDef def)
        => def == JobDefOf.Breastfeed
            || def == BodyFluidDefOf.BodyFluid_ForcedBreastfeed;

    static bool IsTargetBreastNeedJob(JobDef def)
        => def == JobDefOf.Milk
            || def == BodyFluidDefOf.BodyFluid_ActiveSuckle
            || def == BodyFluidDefOf.BodyFluid_ComfortLactatingPartner
            || def == BodyFluidDefOf.BodyFluid_PartnerEmptyAssist
            || def == BodyFluidDefOf.BodyFluid_BreastCare;

    static bool IsBreastNeedJob(JobDef def)
        => IsActorBreastNeedJob(def) || IsTargetBreastNeedJob(def);

    static bool IsToiletNeedJob(JobDef def)
        => Matches(def, ToiletNeedJobs);

    public static string BodyPath(Comp_NanoBodysuit comp)
    {
        if (comp == null) return null;
        if (comp.BodyStyle == NanoVisualStyle.Invisible
            && LatexApparelVisualCache.UsesRuntimeNanoStyle(comp.Suit?.def))
            return null;
        switch (comp.BodyForm)
        {
            case NanoBodyForm.Suit:
                return SuitPath(comp);
            case NanoBodyForm.Harness:
                return "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoHarness/Harness";
            default:
                return comp.RobeWorn
                    ? "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoRobe/LatexBodySuit"
                    : null;
        }
    }

    static string SuitPath(Comp_NanoBodysuit comp)
    {
        string folder = "BodyFluid_NanoSuit";
        if (comp.OpenBreasts && comp.OpenGenitals && comp.OpenAnus) folder = "BodyFluid_NanoSuit_OpenAll";
        else if (comp.OpenBreasts && comp.OpenGenitals) folder = "BodyFluid_NanoSuit_OpenBreastsGenitals";
        else if (comp.OpenBreasts && comp.OpenAnus) folder = "BodyFluid_NanoSuit_OpenBreastsAnus";
        else if (comp.OpenGenitals && comp.OpenAnus) folder = "BodyFluid_NanoSuit_OpenGenitalsAnus";
        else if (comp.OpenBreasts) folder = "BodyFluid_NanoSuit_OpenBreasts";
        else if (comp.OpenGenitals) folder = "BodyFluid_NanoSuit_OpenGenitals";
        else if (comp.OpenAnus) folder = "BodyFluid_NanoSuit_OpenAnus";

        string path = "Things/Pawn/Humanlike/Apparel/" + folder + "/LatexBodySuit";
        if (folder != "BodyFluid_NanoSuit" && !TextureExists(path))
            return "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoSuit/LatexBodySuit";
        return path;
    }

    public static string HoodPath(Comp_NanoBodysuit comp)
    {
        if (comp == null) return null;
        if (comp.HoodStyle == NanoVisualStyle.Invisible
            && LatexApparelVisualCache.UsesRuntimeNanoStyle(comp.Suit?.def))
            return null;
        switch (comp.HoodForm)
        {
            case NanoHoodForm.Hood:
                return "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoHood/LatexHood";
            case NanoHoodForm.Cat:
                return "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoHoodCat/LatexHoodCat";
            case NanoHoodForm.Glory:
                return "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoGloryHoleHood/LatexGloryHoleHood";
            default:
                return null;
        }
    }

    public static bool TextureExists(string path)
    {
        if (path.NullOrEmpty()) return false;
        return HasMulti(path)
            || HasMulti(path + "_Female")
            || HasMulti(path + "_Male");
    }

    public static string ResolveBodyGraphicPath(Pawn pawn, BodyTypeDef bodyType, string basePath)
    {
        if (basePath.NullOrEmpty()) return basePath;
        string body = bodyType?.defName ?? pawn?.story?.bodyType?.defName;
        if (!body.NullOrEmpty())
        {
            int size = BreastIndex(pawn);
            string sized = basePath + "_" + body + "_Human_" + size;
            if (HasMulti(sized)) return sized;
            string typed = basePath + "_" + body;
            if (HasMulti(typed)) return typed;
        }
        if (HasMulti(basePath)) return basePath;
        if (HasMulti(basePath + "_Female")) return basePath + "_Female";
        if (HasMulti(basePath + "_Male")) return basePath + "_Male";
        return basePath;
    }

    static bool HasMulti(string path)
        => ContentFinder<Texture2D>.Get(path + "_south", reportFailure: false) != null;

    static int BreastIndex(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !pawn.HasAnyIntactBreast()) return 0;
        var list = pawn.GetBreastsCached();
        if (list == null || list.Count == 0) return 3;
        float sev = 0f;
        for (int i = 0; i < list.Count; i++)
            sev += list[i].Severity;
        sev /= list.Count;
        return Mathf.Clamp(Mathf.RoundToInt(sev * 6f), 0, 6);
    }

    public static bool IsBodyNeedActive(Pawn pawn)
    {
        if (pawn == null) return false;
        JobDef cur = pawn.CurJobDef;
        if (Matches(cur, BodyNeedJobs) || IsActorBreastNeedJob(cur))
            return true;
        if (cur == BodyFluidDefOf.BodyFluid_BreastCare
            && (pawn.CurJob?.targetA.Thing == null || pawn.CurJob.targetA.Thing == pawn))
            return true;
        return AnyoneTargeting(pawn, body: true);
    }

    public static bool IsMouthNeedActive(Pawn pawn)
    {
        if (pawn == null) return false;
        return IsMouthNeedJob(pawn.CurJobDef);
    }

    static bool AnyoneTargeting(Pawn pawn, bool body)
    {
        Map map = pawn.MapHeld;
        if (map?.mapPawns == null) return false;
        var spawned = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < spawned.Count; i++)
        {
            Pawn other = spawned[i];
            Job job = other?.CurJob;
            if (job?.def == null) continue;
            if (body)
            {
                if (Matches(job.def, BodyNeedJobs))
                {
                    if (job.targetA.Thing == pawn || job.targetB.Thing == pawn || job.targetC.Thing == pawn)
                        return true;
                }
                else if (IsTargetBreastNeedJob(job.def) && job.targetA.Thing == pawn)
                {
                    return true;
                }
                continue;
            }
            if (!IsMouthNeedJob(job.def)) continue;
            if (job.targetA.Thing == pawn || job.targetB.Thing == pawn || job.targetC.Thing == pawn)
                return true;
        }
        return false;
    }

    public static bool IsBodyNeedJob(JobDef def)
        => Matches(def, BodyNeedJobs) || IsBreastNeedJob(def);

    public static bool IsMouthNeedJob(JobDef def)
        => def == JobDefOf.Ingest
            || def == BodyFluidDefOf.BodyFluid_EatFromBedsideStation
            || def == BodyFluidDefOf.BodyFluid_ActiveSuckle
            || def == BodyFluidDefOf.BodyFluid_StealMilk
            || def == BodyFluidDefOf.BodyFluid_ComfortLactatingPartner;

    static bool Matches(JobDef def, string[] names)
    {
        if (def?.defName == null) return false;
        for (int i = 0; i < names.Length; i++)
        {
            if (def.defName == names[i]) return true;
        }
        return false;
    }

    public static HediffDef PluggedDef => PluggedHediffUtil.Def;
}
