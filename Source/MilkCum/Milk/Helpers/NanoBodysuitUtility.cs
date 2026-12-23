using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using rjw;
using rjwex;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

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
    Basic = 1,
    Forced = 2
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
            && (thing.def == MilkCumDefOf.MilkCum_NanoBodysuit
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
            any ??= comp;
            if (IsFullBodyNanoApparel(a.def)) full = comp;
        }
        return full ?? any;
    }

    public static void CollectWornNanoApparels(Pawn pawn, List<Apparel> dest)
    {
        dest?.Clear();
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null || dest == null) return;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a?.TryGetComp<Comp_NanoBodysuit>() != null)
                dest.Add(a);
        }
    }

    public static Comp_NanoBodysuit GetWornCompForPart(Pawn pawn, NanoBodysuitQueryPart part)
    {
        if (part == NanoBodysuitQueryPart.Default) return GetWornComp(pawn);
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;

        Comp_NanoBodysuit full = null;
        Comp_NanoBodysuit upper = null;
        Comp_NanoBodysuit lower = null;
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
        }

        if (full != null) return full;
        return part switch
        {
            NanoBodysuitQueryPart.Breasts => upper,
            NanoBodysuitQueryPart.Genitals or NanoBodysuitQueryPart.Bladder or NanoBodysuitQueryPart.Anus => lower,
            _ => GetWornComp(pawn),
        };
    }

    internal static bool IsFullBodyNanoApparel(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName;
        if (n == "MilkCum_NanoBodysuit" || n == "MilkCum_CyberBitchSuit" || n == "RDF_PetSuit") return true;
        if (n.StartsWith("LL_LivingLatex") && n.Contains("Catsuit")) return true;
        if (n.StartsWith("LL_TransparentLivingLatex") && n.Contains("Catsuit")) return true;
        if (n == "MilkCum_NanoSuit" || n == "MilkCum_NanoRobe" || n == "RDF_Dollsuit") return true;
        return false;
    }

    internal static bool IsUpperPieceNano(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName;
        return n.Contains("LivingLatexBra") || n == "RDF_LatexBra";
    }

    internal static bool IsLowerPieceNano(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName;
        return n.Contains("LivingLatexUnderwear") || n == "RDF_Underwear";
    }

    public static bool IsWrapped(Pawn pawn)
    {
        Comp_NanoBodysuit comp = GetWornComp(pawn);
        return comp != null && comp.BodyForm == NanoBodyForm.Suit;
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
        if (nano == null || nano.BodyForm == NanoBodyForm.None) return false;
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

    /// <summary>查询用。胸部开口打开或胸部未上锁时可接触。</summary>
    public static bool CanQueryBreastAccess(Pawn wearer)
    {
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || comp.BodyForm == NanoBodyForm.None) return true;
        return comp.OpenBreasts || !comp.BreastsLocked;
    }

    /// <summary>查询用。下体开口打开或下体未上锁时可接触。</summary>
    public static bool CanQueryGenitalAccess(Pawn wearer)
    {
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || comp.BodyForm == NanoBodyForm.None) return true;
        return comp.OpenGenitals || !comp.GenitalsLocked;
    }

    /// <summary>亲喂等胸部访问：只看胸部位锁，忽略整衣主锁；可开时打开胸部开口。</summary>
    public static bool TryOpenBreastOpeningForAccess(Pawn wearer, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || comp.BodyForm == NanoBodyForm.None) return true;
        if (comp.OpenBreasts) return true;
        // 调用方已做过权限判定（持钥人可开锁着的部位），这里按持钥开口
        return comp.SetOpening(breasts: true, byKeyholder: true);
    }

    /// <summary>取精手术等私处访问：只看私处部位锁，忽略整衣主锁；可开时打开私处开口。</summary>
    public static bool TryOpenGenitalOpeningForAccess(Pawn wearer, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || comp.BodyForm == NanoBodyForm.None) return true;
        if (comp.OpenGenitals) return true;
        // 调用方已做过权限判定（持钥人可开锁着的部位），这里按持钥开口
        return comp.SetOpening(genitals: true, byKeyholder: true);
    }

    /// <summary>查询用（厕所等）。忽略整衣主锁：私处或后庭部位锁着且对应开口未开时才拒绝。</summary>
    public static bool CanQueryBodyAccess(Pawn wearer, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp != null && comp.BodyForm != NanoBodyForm.None
            && ((comp.GenitalsLocked && !comp.OpenGenitals) || (comp.AnusLocked && !comp.OpenAnus)))
        {
            failKey = "MilkCum.NanoSuitBodyLocked";
            return false;
        }
        return true;
    }

    /// <summary>工单开始时调用。按子锁决定是否自动局部开口或切换形态。</summary>
    public static bool TryOpenBodyForAccess(Pawn wearer, out string failKey)
        => TryOpenBodyForAccess(wearer, null, out failKey);

    public static bool TryOpenBodyForAccess(Pawn wearer, JobDef need, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || comp.BodyForm == NanoBodyForm.None) return true;
        if (IsBreastNeedJob(need))
        {
            if (comp.OpenBreasts) return true;
            if (comp.BreastsLocked)
            {
                failKey = "MilkCum.NanoSuitBodyLocked";
                return false;
            }
            return comp.SetOpening(breasts: true, ai: true);
        }
        if (IsToiletNeedJob(need) || IsBodyNeedJob(need))
        {
            if (comp.OpenGenitals && comp.OpenAnus) return true;
            // 私处/后庭开口忽略整衣主锁；仅看部位锁
            if (comp.GenitalsLocked || comp.AnusLocked)
            {
                failKey = "MilkCum.NanoSuitBodyLocked";
                return false;
            }
            return comp.SetOpening(genitals: true, anus: true, ai: true);
        }
        return TryOpenBodyForAccess(wearer, AiBodyOpenForm(need), out failKey);
    }

    public static bool TryOpenBodyForAccess(Pawn wearer, NanoBodyForm openAs, out string failKey)
    {
        failKey = null;
        Comp_NanoBodysuit comp = GetWornComp(wearer);
        if (comp == null || comp.BodyForm == NanoBodyForm.None) return true;
        if (comp.IsHololocked)
        {
            failKey = "MilkCum.NanoSuitBodyLocked";
            return false;
        }
        if (openAs == NanoBodyForm.Suit) openAs = NanoBodyForm.Robe;
        return comp.SetBodyForm(openAs, ai: true);
    }

    /// <summary>查询用。头套盖住嘴且上锁时不能进食或说话。</summary>
    public static bool CanQueryMouth(Pawn pawn)
    {
        Comp_NanoBodysuit comp = GetWornComp(pawn);
        if (comp == null || !comp.MouthCovered) return true;
        return !comp.HoodLocked;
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

    public static void NotifyJobStarting(Pawn pawn, Job job)
    {
        if (pawn == null || job?.def == null) return;
        if (IsFluidFeedMachineJob(job.def)) return;
        if (IsMouthNeedJob(job.def))
            TryOpenMouth(pawn, job.def);
        if (IsActorBreastNeedJob(job.def))
        {
            TryOpenBodyForAccess(pawn, job.def, out _);
            if (job.targetA.Thing is Pawn fedPawn && fedPawn != pawn)
                TryOpenMouth(fedPawn, job.def);
            return;
        }
        if (IsTargetBreastNeedJob(job.def))
        {
            Pawn breastOwner = job.targetA.Thing as Pawn;
            if (breastOwner == null && job.def == MilkCumDefOf.MilkCum_BreastCare)
                breastOwner = pawn;
            if (breastOwner != null)
                TryOpenBodyForAccess(breastOwner, job.def, out _);
            return;
        }
        if (IsToiletNeedJob(job.def))
        {
            TryOpenBodyForAccess(pawn, job.def, out _);
            return;
        }
        if (!Matches(job.def, BodyNeedJobs)) return;
        TryOpenBodyForAccess(pawn, job.def, out _);
        OpenBodyTarget(job.targetA.Thing, job.def);
        OpenBodyTarget(job.targetB.Thing, job.def);
        OpenBodyTarget(job.targetC.Thing, job.def);
    }

    public static bool IsFluidFeedMachineJob(JobDef def)
        => def != null
            && (def == MilkCumDefOf.MilkCum_UseFluidFeedMachine
                || def == MilkCumDefOf.MilkCum_ForceFluidFeedMachine);

    static void OpenBodyTarget(Thing thing, JobDef need)
    {
        if (thing is Pawn other)
            TryOpenBodyForAccess(other, need, out _);
    }

    static NanoBodyForm AiBodyOpenForm(JobDef need)
    {
        if (IsToiletNeedJob(need)) return NanoBodyForm.None;
        if (IsBreastNeedJob(need)) return NanoBodyForm.Robe;
        if (IsBodyNeedJob(need)) return NanoBodyForm.Harness;
        return NanoBodyForm.Robe;
    }

    static NanoHoodForm AiHoodOpenForm(JobDef need)
    {
        if (need == null || need == MilkCumDefOf.MilkCum_ComfortLactatingPartner)
            return NanoHoodForm.Glory;
        if (IsMouthNeedJob(need)) return NanoHoodForm.None;
        return NanoHoodForm.Glory;
    }

    static bool IsActorBreastNeedJob(JobDef def)
        => def == JobDefOf.Breastfeed
            || def == MilkCumDefOf.MilkCum_ForcedBreastfeed;

    static bool IsTargetBreastNeedJob(JobDef def)
        => def == JobDefOf.Milk
            || def == MilkCumDefOf.MilkCum_ActiveSuckle
            || def == MilkCumDefOf.MilkCum_ComfortLactatingPartner
            || def == MilkCumDefOf.MilkCum_PartnerEmptyAssist
            || def == MilkCumDefOf.MilkCum_BreastCare;

    static bool IsBreastNeedJob(JobDef def)
        => IsActorBreastNeedJob(def) || IsTargetBreastNeedJob(def);

    static bool IsToiletNeedJob(JobDef def)
        => Matches(def, ToiletNeedJobs);

    public static string BodyPath(Comp_NanoBodysuit comp)
    {
        if (comp == null || comp.BodyStyle == NanoVisualStyle.Invisible) return null;
        switch (comp.BodyForm)
        {
            case NanoBodyForm.Suit:
                return SuitPath(comp);
            case NanoBodyForm.Robe:
                return "Things/Pawn/Humanlike/Apparel/MilkCum_NanoRobe/LatexBodySuit";
            case NanoBodyForm.Harness:
                return "Things/Pawn/Humanlike/Apparel/MilkCum_NanoHarness/Harness";
            default:
                return null;
        }
    }

    static string SuitPath(Comp_NanoBodysuit comp)
    {
        string folder = "MilkCum_NanoSuit";
        if (comp.OpenBreasts && comp.OpenGenitals && comp.OpenAnus) folder = "MilkCum_NanoSuit_OpenAll";
        else if (comp.OpenBreasts && comp.OpenGenitals) folder = "MilkCum_NanoSuit_OpenBreastsGenitals";
        else if (comp.OpenBreasts && comp.OpenAnus) folder = "MilkCum_NanoSuit_OpenBreastsAnus";
        else if (comp.OpenGenitals && comp.OpenAnus) folder = "MilkCum_NanoSuit_OpenGenitalsAnus";
        else if (comp.OpenBreasts) folder = "MilkCum_NanoSuit_OpenBreasts";
        else if (comp.OpenGenitals) folder = "MilkCum_NanoSuit_OpenGenitals";
        else if (comp.OpenAnus) folder = "MilkCum_NanoSuit_OpenAnus";

        string path = "Things/Pawn/Humanlike/Apparel/" + folder + "/LatexBodySuit";
        if (folder != "MilkCum_NanoSuit" && !TextureExists(path))
            return "Things/Pawn/Humanlike/Apparel/MilkCum_NanoSuit/LatexBodySuit";
        return path;
    }

    public static string HoodPath(Comp_NanoBodysuit comp)
    {
        if (comp == null || comp.HoodStyle == NanoVisualStyle.Invisible) return null;
        switch (comp.HoodForm)
        {
            case NanoHoodForm.Hood:
                return "Things/Pawn/Humanlike/Apparel/MilkCum_NanoHood/LatexHood";
            case NanoHoodForm.Cat:
                return "Things/Pawn/Humanlike/Apparel/MilkCum_NanoHoodCat/LatexHoodCat";
            case NanoHoodForm.Glory:
                return "Things/Pawn/Humanlike/Apparel/MilkCum_NanoGloryHoleHood/LatexGloryHoleHood";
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
        if (pawn?.health?.hediffSet == null) return 3;
        var list = pawn.GetBreastList();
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
        if (cur == MilkCumDefOf.MilkCum_BreastCare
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
            || def == MilkCumDefOf.MilkCum_EatFromBedsideStation
            || def == MilkCumDefOf.MilkCum_ActiveSuckle
            || def == MilkCumDefOf.MilkCum_StealMilk
            || def == MilkCumDefOf.MilkCum_ComfortLactatingPartner;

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
