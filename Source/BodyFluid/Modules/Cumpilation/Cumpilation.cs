using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using Cumpilation.Reactions;
using Verse;

namespace Cumpilation;

[StaticConstructorOnStartup]
public static class Cumpilation
{
    static Cumpilation()
    {
        if (Prefs.DevMode)
            ModLog.Message("Cumpilation loaded.");

        // 仅在显式开启 Cumpilation 调试日志时扫描并打印 Def 信息，避免 DevMode 下启动白扫 DefDatabase
        if (Settings.EnableCumpilationDebugLogging)
        {
            GatheringUtility.PrintFluidGatheringDefInfo();
            CumflationUtility.PrintCumflatableInfo();
            ReactionUtility.PrintFluidRecordInfo();
        }
    }
}
