using MilkCum.ACI.Core.Strings;
using MilkCum.ACI.Core.Utilities;
using HarmonyLib;
using RimWorld;
using System;
using System.Linq;
using Verse;

namespace MilkCum.ACI.Core.Mod;

[StaticConstructorOnStartup]
public static class ModInitializer
{
    private static bool _initialized;

    static ModInitializer()
    {
        if (_initialized)
        {
            return;
        }
        try
        {
            if (!AreDefsLoaded())
            {
                Log.Warning("[MilkCum][ACI] Defs not loaded yet, initialization will retry.");
                return;
            }
            if (!ModsConfig.BiotechActive)
            {
                LogUtility.Error("Biotech DLC required but not found - mod will not function.");
                return;
            }
            InitializeCore();
            _initialized = true;
            MilkCum.Core.MilkCumLog.DevMessage("[MilkCum][ACI] initialized.");
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Critical error during mod static initialization", ex);
        }
    }

    private static void InitializeCore()
    {
        MilkCum.ACI.Systems.Ideology.PreceptVisibilityManager.Initialize();
    }

    private static bool AreDefsLoaded()
    {
        if (DefDatabase<ThingDef>.AllDefs.Any() && DefDatabase<PawnRelationDef>.AllDefs.Any() && DefDatabase<GeneDef>.AllDefs.Any())
        {
            return DefDatabase<ThoughtDef>.AllDefs.Any();
        }
        return false;
    }
}
