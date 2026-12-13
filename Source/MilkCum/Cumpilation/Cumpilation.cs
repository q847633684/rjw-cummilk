using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using Cumpilation.Reactions;
using System;
using Verse;

namespace Cumpilation;

[StaticConstructorOnStartup]
public static class Cumpilation
{
    static Cumpilation()
    {
        if (Prefs.DevMode)
            ModLog.Message("Cumpilation loaded.");

        // Print* → ModLog.Debug，已受 EnableCumpilationDebugLogging 门控；此处再跳过枚举，避免关调试时白扫 DefDatabase
        if (Settings.EnableCumpilationDebugLogging || Prefs.DevMode)
        {
            GatheringUtility.PrintFluidGatheringDefInfo();
            CumflationUtility.PrintCumflatableInfo();
            ReactionUtility.PrintFluidRecordInfo();
        }
    }
}
