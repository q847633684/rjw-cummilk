using HarmonyLib;
using MilkCum.Fluids.Cum.Bukkake;
using MilkCum.Fluids.Cum.Cumflation;
using MilkCum.Fluids.Cum.Reactions;
using rjw;
using Verse;

namespace MilkCum.Fluids.Cum.Common;

/// <summary>
/// Centralized TransferFluids extension point:
/// keep one Harmony postfix and delegate to feature handlers in fixed order.
/// </summary>
[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.TransferFluids))]
public static class Patch_TransferFluids_Dispatch
{
    [HarmonyPostfix]
    public static void Postfix(SexProps props)
    {
        TryRun(TransferFluidsReactionHandler.TryHandle, props, nameof(TransferFluidsReactionHandler));
        TryRun(TransferFluidsStuffHandler.TryHandle, props, nameof(TransferFluidsStuffHandler));
        TryRun(TransferFluidsCumflateHandler.TryHandle, props, nameof(TransferFluidsCumflateHandler));
        TryRun(TransferFluidsBukkakeHandler.TryHandle, props, nameof(TransferFluidsBukkakeHandler));
    }

    private static void TryRun(System.Action<SexProps> handler, SexProps props, string name)
    {
        try
        {
            handler?.Invoke(props);
        }
        catch (System.Exception e)
        {
            Log.Warning($"[MilkCum] TransferFluids handler '{name}' failed: {e.Message}");
        }
    }
}
