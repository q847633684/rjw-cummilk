using HarmonyLib;
using RimWorld;

namespace BodyFluid.Compat;

/// <summary>VEF 联动：StorageSettings.CopyFrom 空引用防御（原置于 VanillaChildcareCompat，按职责独立成类）。</summary>
[HarmonyPatch(typeof(StorageSettings), nameof(StorageSettings.CopyFrom))]
public static class VanillaExpandedFrameworkCompat
{
    [HarmonyPrefix]
    public static bool CopyFrom_Prefix(StorageSettings __instance, StorageSettings other)
    {
        if (other == null || __instance == null)
        {
            return false;
        }
        return true;
    }
}
