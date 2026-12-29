using Verse;

namespace Cumpilation.Leaking;

/// <summary>
/// 必须是字段。Fluids 的 CumpilationSettingsOverride 直接写剩余字段。
/// EnableAutoDeflateBucket / Clean / Dirty / Toggle 与 EnableCumSealToggle 均为原版 Cumpilation 字段名（兼容占位，禁止删除），本模组没有对应开关，仅供对方赋值。
/// 自动泄精路径（桶→净所→随地）无开关，见 JobGiver_Deflate。
/// </summary>
public class Settings : ModSettings
{
    public static bool EnableFilthGeneration = true;
    public static bool EnablePrivacy = true;
    public static float AutoDeflateMinSeverity = 0.4f;
    public static float AutoDeflateMaxDistance = 100f;
    public static float LeakMult = 5.0f;
    public static float LeakRate = 1.0f;
    public static float DeflateMult = 5.0f;
    public static float DeflateRate = 1.0f;
    public static bool EnableAutoDeflateBucket = true;
    public static bool EnableAutoDeflateClean = true;
    public static bool EnableAutoDeflateDirty = true;
    public static bool EnableAutoDeflateToggle = false;
    public static bool EnableCumSealToggle = false;

    public override void ExposeData()
    {
        base.ExposeData();
        // 数据已由 BodyFluidSettings.ExposeData 统一读写
    }
}
