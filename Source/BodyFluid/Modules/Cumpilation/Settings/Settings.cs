using Verse;

namespace Cumpilation;

/// <summary>
/// 必须是字段，不能是属性。Menstruation Fluids 的 CumpilationSettingsOverride
/// 用 ldsfld/stsfld 写这些成员；属性会在 JIT 时抛 MissingFieldException。
/// 存档仍由 BodyFluidSettings.ExposeData 读写这些字段。
/// </summary>
public class Settings : ModSettings
{
    public static bool EnableCumflation = true;
    public static float GlobalCumflationModifier = 1.0f;
    public static bool EnableStuffing = true;
    public static float GlobalStuffingModifier = 1.0f;
    public static bool EnableBukkake = true;
    public static float GlobaleBukkakeModifier = 1.0f;
    public static bool EnableBukkakeFaceOverlay = true;
    public static bool EnableBukkakeBodyOverlay = true;
    public static float BukkakeOverlayOpacity = 1f;
    public static bool EnableFluidGatheringWhileCleaning = true;
    public static float MaxGatheringCheckDistance = 15.0f;
    public static bool EnableProgressingConsumptionThoughts = false;
    public static bool EnableOscillationMechanics = true;
    public static bool EnableOscillationMechanicsForAnimals = false;
    public static bool EnableCumpilationDebugLogging = false;

    public override void ExposeData()
    {
        base.ExposeData();
        // 数据已由 BodyFluidSettings.ExposeData 统一读写，此处仅保留空实现以兼容 ModSettings 基类
    }
}
