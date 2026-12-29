using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 声明式 XML 手术总闸扩展：挂在 RecipeDef 的 modExtensions 上，
/// 由 Patch_SurgeryAccessGate 在 Bill.PawnAllowedToStartAnew 与 Recipe_Surgery.ApplyOnPawn 统一拦截。
/// </summary>
public class DefModExtension_SurgeryAccess : DefModExtension
{
    /// <summary>目标统一端口；None 时按传入 BodyPartRecord 动态解析。</summary>
    public UnifiedBodyPort port = UnifiedBodyPort.None;
    /// <summary>术后是否保持开口打开（默认 true，对齐 12.8）。</summary>
    public bool keepOpenAfter = true;
    /// <summary>是否参与医疗排他检查（默认 true）。</summary>
    public bool isMedical = true;
}
