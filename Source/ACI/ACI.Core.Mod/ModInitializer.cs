using ACI.Core.Strings;
using ACI.Core.Utilities;
using HarmonyLib;
using RimWorld;
using System;
using System.Linq;
using Verse;

namespace ACI.Core.Mod;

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
                Log.Warning("[ACI] Defs not loaded yet, initialization will retry.");
                return;
            }
            if (!ModsConfig.BiotechActive)
            {
                LogUtility.Error("Biotech DLC required but not found - mod will not function.");
                return;
            }
            InitializeCore();
            _initialized = true;
            Log.Message("[Allow Consensual Incest] Mod initialized successfully!");
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Critical error during mod static initialization", ex);
        }
    }

    private static void InitializeCore()
    {
        DefStringUpdater.ApplyThemeToStrings();
        LoreThemeManager.ApplyCurrentTheme();
        ACI.Systems.Ideology.PreceptVisibilityManager.Initialize();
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
