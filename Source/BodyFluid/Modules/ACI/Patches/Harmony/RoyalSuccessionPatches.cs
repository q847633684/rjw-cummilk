using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Patches.Harmony;

/// <summary>
/// Vanilla Ideology Expanded - Memes（packageId VanillaExpanded.VMemesE，程序集 VanillaMemesExpanded）。
/// 旧 API <c>VanillaIdeologyExpanded_Memes.RoyalSuccessionUtility.GetSuccessor</c> 已移除；
/// 现版在 <c>MapComponent_RoyaltyInheritance.CheckFirstBorn</c> 里给王权称号指定继承人（长子优先）。
/// 开启 ACI 血脉继承时，在子女中优先强血脉基因持有者。
/// </summary>
public static class RoyalSuccessionPatches
{
    private static bool _initialized;
    private static bool? _vieModDetected;
    private static MethodInfo _checkFirstBorn;

    public static bool IsVIEMemesActive
    {
        get
        {
            if (!_vieModDetected.HasValue)
            {
                // About 为 VanillaExpanded.VMemesE；IsActive 大小写不敏感
                _vieModDetected = ModsConfig.IsActive("VanillaExpanded.VMemesE")
                    || ModsConfig.IsActive("vanillaexpanded.vmemese");
            }
            return _vieModDetected.Value;
        }
    }

    public static void Initialize()
    {
        if (!IsVIEMemesActive)
            return;
        try
        {
            Type mapComp = AccessTools.TypeByName("VanillaMemesExpanded.MapComponent_RoyaltyInheritance");
            if (mapComp == null)
            {
                // 静默：模组在但类型改名时跳过
                return;
            }
            _checkFirstBorn = AccessTools.Method(mapComp, "CheckFirstBorn", new[] { typeof(Pawn) });
            // 1.7 VME 确认为实例方法 Pawn CheckFirstBorn(Pawn)；签名不符时跳过，避免 Harmony 失败丢掉本补丁类
            if (_checkFirstBorn != null && !IsSupportedCheckFirstBorn(_checkFirstBorn))
            {
                LogUtility.Warning(
                    $"VIE CheckFirstBorn signature is not Pawn CheckFirstBorn(Pawn); royalty bridge skipped",
                    LogUtility.LogCategory.Compatibility);
                _checkFirstBorn = null;
            }
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error initializing VIE Memes royalty inheritance bridge", ex, LogUtility.LogCategory.Compatibility);
        }
    }

    [HarmonyPatch]
    public static class Patch_CheckFirstBorn
    {
        public static bool Prepare()
        {
            if (!_initialized)
            {
                _initialized = true;
                Initialize();
            }
            return IsVIEMemesActive && _checkFirstBorn != null;
        }

        public static MethodBase TargetMethod() => _checkFirstBorn;

        /// <summary>
        /// VME 原逻辑：存活子女按年龄取最年长。开启血脉继承且理念有 Inherited 戒律时，
        /// 若子女中有人带强血脉基因，则按强血、近亲、血脉世代、社交、年龄优先，不再纯长子。
        /// </summary>
        [HarmonyPrefix]
        public static bool Prefix(Pawn pawn, ref Pawn __result)
        {
            if (ACIMod.Settings?.enableBloodlineSuccession != true)
                return true;
            if (pawn?.Ideo == null || !HasInheritedTitlesPrecept(pawn.Ideo))
                return true;
            if (pawn.relations == null)
                return true;

            List<Pawn> children = pawn.relations.Children
                .Where(c => c != null && !c.Dead && c.RaceProps?.Humanlike == true)
                .ToList();
            if (children.Count == 0)
                return true;
            if (!children.Any(BloodlineUtility.HasStrongBloodGene))
                return true;

            __result = PickBloodlineHeir(children);
            return false;
        }

        static Pawn PickBloodlineHeir(List<Pawn> candidates)
        {
            if (candidates == null || candidates.Count == 0)
                return null;
            return candidates
                .Select(c => new
                {
                    Pawn = c,
                    Generation = BloodlineUtility.GetBloodlineGeneration(c),
                    HasStrongBlood = BloodlineUtility.HasStrongBloodGene(c),
                    HasInbred = BloodlineUtility.HasInbredGene(c),
                    Age = c.ageTracker?.AgeBiologicalYears ?? 0,
                    Social = c.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0
                })
                .OrderByDescending(c => c.HasStrongBlood)
                .ThenBy(c => c.HasInbred)
                .ThenByDescending(c => c.Generation)
                .ThenByDescending(c => c.Social)
                .ThenByDescending(c => c.Age)
                .FirstOrDefault()?.Pawn;
        }
    }

    static bool IsSupportedCheckFirstBorn(MethodInfo method)
    {
        if (method == null || method.IsStatic || method.ReturnType != typeof(Pawn)) return false;
        ParameterInfo[] ps = method.GetParameters();
        return ps.Length == 1 && ps[0].ParameterType == typeof(Pawn);
    }

    public static bool HasInheritedTitlesPrecept(Ideo ideo)
    {
        if (ideo?.PreceptsListForReading == null)
            return false;
        return ideo.PreceptsListForReading.Any(p => p.def?.defName == "VME_TitleInheritance_Inherited");
    }
}
