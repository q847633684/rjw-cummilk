using HarmonyLib;
using Verse;
using RimWorld;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;
namespace BodyFluid.Lactation;

// 新开局/读档事件已迁至 GameComponent_BodyFluidLifecycle（原生 StartedNewGame/LoadedGame）。
// 这里仅保留 PreResolve 时机（Def 解析前）必须的 DefGenerator 补丁。
[HarmonyPatch(typeof(DefGenerator))]
public static class DefGenerator_Patch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(DefGenerator.GenerateImpliedDefs_PreResolve))]
    public static void GenerateImpliedDefs_PreResolve_Prefix()
    {
        EventHelper.TriggerPostLoadLong();
    }
}
