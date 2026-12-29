using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public static class PawnBodyUtilExtensions
{
    /// <summary>双人床等全部床主（复审 C2）。</summary>
    public static IEnumerable<Pawn> GetBedOwners(this Building_Bed bed)
    {
        if (bed == null) yield break;
        var c = bed.GetComp<CompAssignableToPawn>();
        if (c?.AssignedPawns == null) yield break;
        foreach (Pawn p in c.AssignedPawns)
        {
            if (p != null && !p.Destroyed)
                yield return p;
        }
    }

    /// <summary>分娩后首次泌乳成就类记忆；仅当尚未拥有该记忆时发放，供原版/RJW 分娩入口统一调用。</summary>
    public static void TryGiveFirstLactationBirthMemory(Pawn mother)
    {
        if (mother == null || BodyFluidDefOf.BodyFluid_FirstLactationBirth == null || mother.needs?.mood?.thoughts?.memories == null) return;
        if (mother.needs.mood.thoughts.memories.Memories.Any(m => m.def == BodyFluidDefOf.BodyFluid_FirstLactationBirth)) return;
        mother.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_FirstLactationBirth);
    }

    public static bool IsAdult(this Pawn pawn)
    {
        if (pawn?.RaceProps?.Humanlike == true)
        {
            // 人形跟全局成年线。少年阶段默认 developmentalStage=Adult，不能再当作成年门槛。
            return pawn.ageTracker != null
                && pawn.ageTracker.AgeBiologicalYearsFloat >= BodyFluidSettings.HumanlikeAdultMinYears;
        }
        if (pawn.ageTracker == null) { return true; }
        if (pawn.IsNormalAnimal())
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > BodyFluidSettings.animalBreastfeed.BabyAge;
        }
        else if (pawn.RaceProps.IsMechanoid)
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > BodyFluidSettings.mechanoidBreastfeed.BabyAge;
        }
        return true;
    }

    /// <summary>是否为可亲喂婴儿/幼体（独立于全局成年线 adultMinYears）。
    /// 人形严格遵循原版 0–2 岁 DevelopmentalStage.Baby；动物/机械体沿用 Baby 阶段或 ≤ 各自 BabyAge。</summary>
    public static bool IsBabyForNursing(this Pawn pawn)
    {
        if (pawn == null) return false;
        if (pawn.RaceProps?.Humanlike == true)
            return pawn.DevelopmentalStage == DevelopmentalStage.Baby;
        if (pawn.ageTracker == null) return false;
        DevelopmentalStage stage = pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult;
        if (pawn.IsNormalAnimal())
            return stage <= DevelopmentalStage.Baby || pawn.ageTracker.AgeBiologicalYearsFloat <= BodyFluidSettings.animalBreastfeed.BabyAge;
        if (pawn.RaceProps?.IsMechanoid == true)
            return stage <= DevelopmentalStage.Baby || pawn.ageTracker.AgeBiologicalYearsFloat <= BodyFluidSettings.mechanoidBreastfeed.BabyAge;
        return stage <= DevelopmentalStage.Baby;
    }

    public static HediffComp_BodyFluidLactating LactatingHediffComp(this Pawn pawn) => pawn?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating)?.TryGetComp<HediffComp_BodyFluidLactating>();
    public static Hediff LactatingHediff(this Pawn pawn) => pawn?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating);
    public static HediffWithComps_BodyFluidLactating LactatingHediffWithComps(this Pawn pawn) => pawn.LactatingHediff() as HediffWithComps_BodyFluidLactating;

    /// <summary>获取全局“胸部”身体部位（优先 Chest，避免把左右乳/乳头叶节点误当成全局胸部挂点）。无 Chest 时回退其他含 Breast 部位或 Torso。</summary>
    public static BodyPartRecord GetBreastOrChestPart(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return null;
        var parts = pawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Undefined, null, null);
        BodyPartRecord chest = null, otherBreast = null, torso = null;
        foreach (var p in parts)
        {
            if (p?.def?.defName == null) continue;
            var dn = p.def.defName;
            if (dn == "Chest") { chest = p; break; }
            if (otherBreast == null && !IsBodyFluidBreastLeafDef(p.def)
                && dn.IndexOf("Breast", System.StringComparison.OrdinalIgnoreCase) >= 0)
                otherBreast = p;
            if (dn == "Torso") torso = p;
        }
        return chest ?? otherBreast ?? torso;
    }

    static bool IsBodyFluidBreastLeafDef(BodyPartDef def)
        => def != null && (def == BodyFluidDefOf.BodyFluid_LeftBreast
            || def == BodyFluidDefOf.BodyFluid_RightBreast
            || def == BodyFluidDefOf.BodyFluid_LeftNipple
            || def == BodyFluidDefOf.BodyFluid_RightNipple);

    /// <summary>该种族 BodyDef 是否挂载了真实左/右乳叶节点。</summary>
    public static bool HasRealBreastLeafParts(this Pawn pawn)
    {
        var all = pawn?.RaceProps?.body?.AllParts;
        if (all == null) return false;
        BodyPartDef leftDef = BodyFluidDefOf.BodyFluid_LeftBreast;
        BodyPartDef rightDef = BodyFluidDefOf.BodyFluid_RightBreast;
        if (leftDef == null && rightDef == null) return false;
        for (int i = 0; i < all.Count; i++)
        {
            BodyPartDef d = all[i]?.def;
            if (d != null && (d == leftDef || d == rightDef))
                return true;
        }
        return false;
    }

    /// <summary>指定侧真实乳叶节点是否被毁/缺失（仅当种族 BodyDef 含该节点时才判缺失）。</summary>
    public static bool IsBreastSideMissing(this Pawn pawn, bool isLeft)
    {
        if (pawn?.health?.hediffSet == null) return false;
        BodyPartDef targetDef = isLeft ? BodyFluidDefOf.BodyFluid_LeftBreast : BodyFluidDefOf.BodyFluid_RightBreast;
        if (targetDef == null) return false;
        var all = pawn.RaceProps?.body?.AllParts;
        if (all == null) return false;
        BodyPartRecord record = null;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i]?.def == targetDef)
            {
                record = all[i];
                break;
            }
        }
        if (record == null) return false;
        return pawn.health.hediffSet.PartIsMissing(record);
    }

    /// <summary>该种族 BodyDef 是否定义并挂载了指定 BodyPartDef（无论当前是否缺失）。</summary>
    public static bool HasBodyPartDefInRace(this Pawn pawn, BodyPartDef def)
    {
        if (def == null) return false;
        var all = pawn?.RaceProps?.body?.AllParts;
        if (all == null) return false;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i]?.def == def) return true;
        }
        return false;
    }

    /// <summary>指定侧真实乳头叶节点是否被毁/缺失（仅当种族 BodyDef 含该节点时才判缺失）。</summary>
    public static bool IsNippleSideMissing(this Pawn pawn, bool isLeft)
    {
        if (pawn?.health?.hediffSet == null) return false;
        BodyPartDef targetDef = isLeft ? BodyFluidDefOf.BodyFluid_LeftNipple : BodyFluidDefOf.BodyFluid_RightNipple;
        if (targetDef == null) return false;
        var all = pawn.RaceProps?.body?.AllParts;
        if (all == null) return false;
        BodyPartRecord record = null;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i]?.def == targetDef)
            {
                record = all[i];
                break;
            }
        }
        if (record == null) return false;
        return pawn.health.hediffSet.PartIsMissing(record);
    }

    /// <summary>是否至少有一侧未缺失的真实乳头；无真实乳叶节点种族回退 HasAnyIntactBreast()。</summary>
    public static bool HasAnyIntactNipple(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        if (pawn.HasRealBreastLeafParts())
            return !pawn.IsNippleSideMissing(isLeft: true) || !pawn.IsNippleSideMissing(isLeft: false);
        return pawn.HasAnyIntactBreast();
    }

    /// <summary>是否至少有一侧未缺失的真实乳房；无真实叶节点种族沿用 RJW GetBreastList().Count &gt; 0。</summary>
    public static bool HasAnyIntactBreast(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        if (pawn.HasRealBreastLeafParts())
            return !pawn.IsBreastSideMissing(isLeft: true) || !pawn.IsBreastSideMissing(isLeft: false);
        var list = pawn.GetBreastsCached();
        return list != null && list.Count > 0;
    }

    /// <summary>获取指定侧真实乳叶节点（或乳头）；无叶节点种族回退 GetBreastOrChestPart。</summary>
    public static BodyPartRecord GetBreastSidePart(this Pawn pawn, bool isLeft, bool nipple = false)
    {
        if (pawn?.health?.hediffSet == null) return null;
        BodyPartDef targetDef = nipple
            ? (isLeft ? BodyFluidDefOf.BodyFluid_LeftNipple : BodyFluidDefOf.BodyFluid_RightNipple)
            : (isLeft ? BodyFluidDefOf.BodyFluid_LeftBreast : BodyFluidDefOf.BodyFluid_RightBreast);
        if (targetDef != null)
        {
            foreach (var p in pawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Undefined, null, null))
            {
                if (p?.def == targetDef) return p;
            }
            if (pawn.HasRealBreastLeafParts())
                return null;
        }
        return pawn.GetBreastOrChestPart();
    }

    /// <summary>获取“生殖器”身体部位，用于将精液相关 hediff 挂在健康页的生殖器行。优先使用 RJW Genital_Helper.get_genitalsBPR，否则从身体中找 Genitals 或 Anus。无合适部位时返回 null。</summary>
    public static BodyPartRecord GetGenitalsPart(this Pawn pawn)
    {
        if (pawn == null) return null;
        try
        {
            var bpr = Genital_Helper.get_genitalsBPR(pawn);
            if (bpr != null) return bpr;
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[BodyFluid] GetGenitalsPart RJW probe failed: {e.Message}", 0x4D434605);
        }
        if (pawn.health?.hediffSet == null) return null;
        var parts = pawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Undefined, null, null);
        BodyPartRecord genitals = null, anus = null;
        foreach (var p in parts)
        {
            if (p?.def?.defName == null) continue;
            if (p.def.defName == "Genitals") genitals = p;
            if (p.def.defName == "Anus") anus = p;
        }
        return genitals ?? anus;
    }

    public static float DistanceTo(this Pawn pawn, Pawn other)
    {
        if (pawn.Map != other.Map || pawn.Map == null || other.Map == null) return float.MaxValue;
        return pawn.Position.DistanceTo(other.Position);
    }

    public static void Set(this CompProperties_Milkable comp, RaceMilkType value, bool isHumanlike = true)
    {
        comp.milkDef = value.milkTypeDefName.NullOrEmpty()
            ? null
            : DefDatabase<ThingDef>.GetNamedSilentFail(value.milkTypeDefName);
        comp.milkAmount = value.milkAmount;
        if (isHumanlike)
        {
            comp.milkIntervalDays = 1;
            comp.milkFemaleOnly = false;
        }
        else if (comp.milkIntervalDays <= 0)
        {
            comp.milkIntervalDays = 1;
        }
    }

    public static Comp_BodyFluidMilkable Comp_BodyFluidMilkable(this ThingWithComps thing)
    {
        if (thing is not Pawn pawn) { return null; }
        // BUG-02：不再运行期 AllComps.Add（绕过 Initialize/PostSpawnSetup）；
        // 启动期 Comp_BodyFluidMilkableInjector 已向所有种族注入 CompProperties_BodyFluidMilkable。
        return pawn.TryGetComp<Comp_BodyFluidMilkable>();
    }

    public static bool IsNormalAnimal(this Pawn pawn) => pawn.IsAnimal && !pawn.IsMutant;

    /// <summary>殖民地成年可生育正常雌性动物（不含 Severity/泌乳状态；常开写入守卫在 LactationMaintain）。</summary>
    public static bool IsAdultFemaleAnimalOfColony(this Pawn pawn)
    {
        return pawn.Faction == Faction.OfPlayer
            && pawn.IsNormalAnimal()
            && pawn.gender != Gender.Male
            && pawn.ageTracker.CurLifeStage?.reproductive == true;
    }
}
