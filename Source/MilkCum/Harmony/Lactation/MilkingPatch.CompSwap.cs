using System.Collections.Generic;
using HarmonyLib;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Harmony;

[HarmonyPatch(typeof(CompMilkable))]
public static class CompMilkable_Patch
{
    [HarmonyPrefix]
    [HarmonyPatch("Active", MethodType.Getter)]
    [HarmonyPriority(Priority.First)]
    public static bool Get_Active_Prefix(CompMilkable __instance, ref bool __result)
    {
        // 仅压制「纯原版 CompMilkable」；CompEquallyMilkable 继承 CompMilkable，必须走自身 Active。
        if (__instance is CompEquallyMilkable) return true;
        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(CompProperties_Milkable))]
[HarmonyPatch(MethodType.Constructor)]
public static class CompProperties_Milkable_Patch
{
    [HarmonyPostfix]
    public static void Postfix(CompProperties_Milkable __instance)
    {
        __instance.compClass = typeof(CompEquallyMilkable);
    }

    /// <summary>
    /// XML/Def 在 StaticConstructorOnStartup 之前就构造好了 CompProperties，Constructor 补丁赶不上。
    /// 必须在 CallAll 里把已有 props.compClass 改成 CompEquallyMilkable，否则 InitializeComps 仍造出原版 CompMilkable，
    /// 再惰性 AllComps.Add 第二份 CompEquallyMilkable（未完整 Initialize）——与进图原生硬崩同窗。
    /// </summary>
    public static void ForceAllMilkablePropsToEqualComp()
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            List<CompProperties> comps = def?.comps;
            if (comps == null) continue;
            for (int i = 0; i < comps.Count; i++)
            {
                if (comps[i] is CompProperties_Milkable milkProps)
                    milkProps.compClass = typeof(CompEquallyMilkable);
            }
        }
    }
}

[HarmonyPatch(typeof(ThingWithComps))]
public static class ThingWithComps_Patch
{
    /// <summary>
    /// 仅对已声明 CompProperties_Milkable 的 Pawn 确保唯一的 CompEquallyMilkable。
    /// 去掉误建的原版 CompMilkable，避免双 Comp。
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ThingWithComps.InitializeComps))]
    public static void InitializeComps_Post(ThingWithComps __instance)
    {
        if (__instance is not Pawn pawn) return;
        CompProperties_Milkable props = pawn.def?.GetCompProperties<CompProperties_Milkable>();
        if (props == null) return;
        props.compClass = typeof(CompEquallyMilkable);
        EnsureSingleEqualMilkableComp(pawn, props);
    }

    internal static void EnsureSingleEqualMilkableComp(Pawn pawn, CompProperties_Milkable props)
    {
        if (pawn?.AllComps == null || props == null) return;
        CompEquallyMilkable equal = null;
        for (int i = pawn.AllComps.Count - 1; i >= 0; i--)
        {
            ThingComp c = pawn.AllComps[i];
            if (c is CompEquallyMilkable em)
            {
                equal = em;
                continue;
            }
            // 原版 CompMilkable（非 Equally）与 Equally 并存时移除原版，避免双 tick / 状态分裂。
            if (c is CompMilkable)
                pawn.AllComps.RemoveAt(i);
        }
        if (equal != null) return;

        equal = new CompEquallyMilkable { parent = pawn };
        pawn.AllComps.Add(equal);
        equal.Initialize(props);
    }
}
