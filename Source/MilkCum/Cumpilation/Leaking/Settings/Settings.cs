using Verse;

namespace Cumpilation.Leaking
{
    /// <summary>
    /// 必须是字段。Fluids 的 CumpilationSettingsOverride 直接写这些字段。
    /// EnableAutoDeflateToggle / EnableCumSealToggle 是原版 Cumpilation 字段名，本模组没有对应玩法，仅供对方赋值。
    /// </summary>
    public class Settings : ModSettings
    {
        public static bool EnableFilthGeneration = true;
        /// <summary>Fluids CumpilationSettingsOverride 会写此字段；本模可选自动泄入精液桶。</summary>
        public static bool EnableAutoDeflateBucket = false;
        public static bool EnableAutoDeflateClean = false;
        public static bool EnableAutoDeflateDirty = false;
        public static bool EnablePrivacy = true;
        public static float AutoDeflateMinSeverity = 0.4f;
        public static float AutoDeflateMaxDistance = 100f;
        public static float LeakMult = 5.0f;
        public static float LeakRate = 1.0f;
        public static float DeflateMult = 5.0f;
        public static float DeflateRate = 1.0f;
        public static bool EnableAutoDeflateToggle = false;
        public static bool EnableCumSealToggle = false;

        public override void ExposeData()
        {
            base.ExposeData();
            // 数据已由 EqualMilkingSettings.ExposeData 统一读写
        }
    }
}
