using Verse;

namespace MilkCum.Core;

/// <summary>本模日志约定：对外 Warning/Error 用 <c>[MilkCum]</c>；启动成功类 Message 仅 DevMode。</summary>
public static class MilkCumLog
{
    public static void DevMessage(string message)
    {
        if (Prefs.DevMode)
            Log.Message(message);
    }
}
