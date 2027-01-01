using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Latex;

/// <summary>
/// 动态部位覆盖判定：按活体/纳米紧身衣当前形态实时返回 BodyPartGroupIsCovered。
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.BodyPartGroupIsCovered))]
public static class Patch_NanoSuit_BodyPartGroupIsCovered
{
    public static void Postfix(Pawn_ApparelTracker __instance, BodyPartGroupDef bp, ref bool __result)
    {
        if (__instance?.pawn == null || bp == null) return;
        var worn = __instance.WornApparel;
        if (worn == null || worn.Count == 0) return;

        bool hasDynamic = false;
        for (int i = 0; i < worn.Count; i++)
        {
            if (NanoSuitCoveragePolicy.IsDynamicMorphSuit(worn[i]))
            {
                hasDynamic = true;
                break;
            }
        }
        if (!hasDynamic) return;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def?.apparel?.bodyPartGroups == null) continue;
            if (NanoSuitCoveragePolicy.IsDynamicMorphSuit(ap))
            {
                Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
                if (nano != null && NanoSuitCoveragePolicy.CoversBodyPartGroup(nano, bp))
                {
                    __result = true;
                    return;
                }
            }
            else if (ap.def.apparel.bodyPartGroups.Contains(bp))
            {
                __result = true;
                return;
            }
        }
        __result = false;
    }
}

/// <summary>
/// 动态最外层衣物查询：按当前形态与手脚/头套/乳胶袍覆盖返回 FirstApparelOnBodyPart。
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.FirstApparelOnBodyPart))]
public static class Patch_NanoSuit_FirstApparelOnBodyPart
{
    public static void Postfix(Pawn_ApparelTracker __instance, BodyPartRecord part, ref Apparel __result)
    {
        if (__instance?.pawn == null || part == null) return;
        var worn = __instance.WornApparel;
        if (worn == null || worn.Count == 0) return;

        bool hasDynamic = false;
        for (int i = 0; i < worn.Count; i++)
        {
            if (NanoSuitCoveragePolicy.IsDynamicMorphSuit(worn[i]))
            {
                hasDynamic = true;
                break;
            }
        }
        if (!hasDynamic) return;

        for (int i = worn.Count - 1; i >= 0; i--)
        {
            Apparel ap = worn[i];
            if (ap != null && NanoSuitCoveragePolicy.CoversBodyPart(ap, part))
            {
                __result = ap;
                return;
            }
        }
        __result = null;
    }
}

/// <summary>
/// 原版分层护甲结算：
/// - 跳过原版对活体/纳米紧身衣静态 XML 层的单次判定；
/// - 在外衣/外骨骼结算之后，按「乳胶袍（中层）→ 头套（头部）→ 紧身衣/束带（贴身层）」
///   依次独立调用原版 ArmorUtility.ApplyArmor，完全遵循原版“衣服套衣服”独立判定与品质倍率。
/// </summary>
[HarmonyPatch(typeof(ArmorUtility), nameof(ArmorUtility.GetPostArmorDamage))]
public static class Patch_NanoSuit_LayeredArmor
{
    [ThreadStatic]
    internal static bool InGetPostArmorDamage;

    [ThreadStatic]
    internal static bool InCustomNanoRoll;

    delegate void ApplyArmorDelegate(
        ref float damAmount,
        float armorPenetration,
        float armorRating,
        Thing armorThing,
        ref DamageDef damageDef,
        Pawn pawn,
        out bool metalArmor);

    static readonly MethodInfo ApplyArmorMethod = AccessTools.Method(
        typeof(ArmorUtility),
        "ApplyArmor",
        new[]
        {
            typeof(float).MakeByRefType(),
            typeof(float),
            typeof(float),
            typeof(Thing),
            typeof(DamageDef).MakeByRefType(),
            typeof(Pawn),
            typeof(bool).MakeByRefType()
        });

    static readonly ApplyArmorDelegate ApplyArmorInvoker = ApplyArmorMethod != null
        ? (ApplyArmorDelegate)Delegate.CreateDelegate(typeof(ApplyArmorDelegate), ApplyArmorMethod)
        : null;

    public static bool Prepare() => ApplyArmorInvoker != null;

    public static void Prefix()
    {
        InGetPostArmorDamage = true;
    }

    public static void Postfix(
        Pawn pawn,
        float armorPenetration,
        BodyPartRecord part,
        ref DamageDef damageDef,
        ref bool deflectedByMetalArmor,
        ref bool diminishedByMetalArmor,
        ref float __result)
    {
        if (__result <= 0.001f || pawn?.apparel?.WornApparel == null || part == null)
            return;

        StatDef armorStat = damageDef?.armorCategory?.armorRatingStat;
        if (armorStat == null) return;

        var worn = pawn.apparel.WornApparel;
        float dam = __result;

        for (int i = worn.Count - 1; i >= 0 && dam > 0.001f; i--)
        {
            Apparel ap = worn[i];
            if (!NanoSuitCoveragePolicy.IsDynamicMorphSuit(ap)) continue;
            Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
            if (nano == null) continue;

            float baseXml = ap.def.GetStatValueAbstract(armorStat);
            float qualMult = baseXml > 0.001f ? ap.GetStatValue(armorStat) / baseXml : 1f;

            if (NanoSuitCoveragePolicy.RobeCoversPart(nano, part))
            {
                float robeRating = NanoSuitCoveragePolicy.GetDynamicArmorBase(nano, armorStat, NanoArmorLayer.Robe) * qualMult;
                if (robeRating > 0f)
                    RollLayer(ref dam, armorPenetration, robeRating, ap, ref damageDef, pawn, ref deflectedByMetalArmor, ref diminishedByMetalArmor);
            }

            if (dam > 0.001f && NanoSuitCoveragePolicy.HoodCoversPart(nano, part))
            {
                float hoodRating = NanoSuitCoveragePolicy.GetDynamicArmorBase(nano, armorStat, NanoArmorLayer.Hood) * qualMult;
                if (hoodRating > 0f)
                    RollLayer(ref dam, armorPenetration, hoodRating, ap, ref damageDef, pawn, ref deflectedByMetalArmor, ref diminishedByMetalArmor);
            }

            if (dam > 0.001f && NanoSuitCoveragePolicy.BodyCoversPart(nano, part))
            {
                float bodyRating = NanoSuitCoveragePolicy.GetDynamicArmorBase(nano, armorStat, NanoArmorLayer.Body) * qualMult;
                if (bodyRating > 0f)
                    RollLayer(ref dam, armorPenetration, bodyRating, ap, ref damageDef, pawn, ref deflectedByMetalArmor, ref diminishedByMetalArmor);
            }
        }

        __result = dam;
    }

    public static Exception Finalizer(Exception __exception)
    {
        InGetPostArmorDamage = false;
        InCustomNanoRoll = false;
        return __exception;
    }

    static void RollLayer(
        ref float dam,
        float armorPenetration,
        float rating,
        Apparel ap,
        ref DamageDef damageDef,
        Pawn pawn,
        ref bool deflectedByMetalArmor,
        ref bool diminishedByMetalArmor)
    {
        float before = dam;
        InCustomNanoRoll = true;
        try
        {
            ApplyArmorInvoker(ref dam, armorPenetration, rating, ap, ref damageDef, pawn, out bool metalArmor);
            if (dam < 0.001f)
            {
                deflectedByMetalArmor = metalArmor;
                dam = 0f;
            }
            else if (dam < before && metalArmor)
            {
                diminishedByMetalArmor = true;
            }
        }
        finally
        {
            InCustomNanoRoll = false;
        }
    }
}

[HarmonyPatch(typeof(ArmorUtility), "ApplyArmor")]
public static class Patch_NanoSuit_SuppressVanillaStaticArmor
{
    public static bool Prepare() => Patch_NanoSuit_LayeredArmor.Prepare();

    public static bool Prefix(Thing armorThing, out bool metalArmor)
    {
        metalArmor = false;
        if (Patch_NanoSuit_LayeredArmor.InGetPostArmorDamage
            && !Patch_NanoSuit_LayeredArmor.InCustomNanoRoll
            && armorThing is Apparel ap
            && NanoSuitCoveragePolicy.IsDynamicMorphSuit(ap))
        {
            return false;
        }
        return true;
    }
}

/// <summary>
/// 防止小人 AI 反复试图拾取会被当前纳米/活体紧身衣拦截的冲突衣物（内衣、外置袍、头套等）。
/// </summary>
[HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreGain))]
public static class Patch_NanoSuit_OptimizeApparelScore
{
    public static void Postfix(Pawn pawn, Apparel ap, ref float __result)
    {
        if (__result <= -1000f || pawn == null || ap?.def == null) return;
        Comp_NanoBodysuit wornNano = NanoSuitCoveragePolicy.FindDynamicMorphSuit(pawn);
        if (wornNano == null || wornNano.Suit == ap) return;

        if (NanoSuitCoveragePolicy.ConflictsWithWornNanoSuit(wornNano, ap.def, pawn.RaceProps?.body, out _))
            __result = -1000f;
    }
}
