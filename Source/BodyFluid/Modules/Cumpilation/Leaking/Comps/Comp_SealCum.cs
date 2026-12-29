using Verse;
using rjw;
using Cumpilation.Cumflation;
using BodyFluid.RJW;
using RimWorld;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

public class CompProperties_SealCum : CompProperties
{
    public CompProperties_SealCum()
    {
        compClass = typeof(Comp_SealCum);
    }
}

public class Comp_SealCum : ThingComp
{
    private CompProperties_SealCum Props => (CompProperties_SealCum)props;

    /// <summary>未被封堵时可泄精（装备封堵见 <see cref="IsEffectivelySealed"/>）。</summary>
    public bool CanDeflate() => !IsEffectivelySealed();

    /// <summary>AI/派工：物理未封 + 统一权限 Vagina 端口（避免双性阴茎锁误拦）。</summary>
    public bool CanStartDeflateJob()
    {
        if (!CanDeflate()) return false;
        return parent is Pawn p
            && BodyFluid.Lactation.AccessPolicy.Evaluate(new BodyFluid.Lactation.AccessRequest
            {
                Actor = p,
                Target = p,
                TargetPorts = BodyFluid.Data.UnifiedBodyPort.Vagina,
                Intent = BodyFluid.Data.AccessIntent.Use,
                NeedsHands = false
            }).Allowed;
    }

    /// <summary>阴道贞操带或塞子服饰（Cumpilation_Sealed）导致的封堵；无玩家开关。</summary>
    public bool IsEffectivelySealed() => IsSealed();

    /// <summary>兼容原版 Cumpilation 接口（供 RJW parasite 等外部模组 Postfix 挂接阻断漏液）。</summary>
    public bool IsSealed()
    {
        if (parent is not Pawn pawn) return false;
        if (RjwBondageHelper.WearingVaginaChastity(pawn)) return true;
        if (BodyFluid.Lactation.BodyPortResolver.IsPortBlocked(pawn, BodyFluid.Data.UnifiedBodyPort.Vagina)) return true;
        return pawn.health?.hediffSet?.HasHediff(DefOfs.Cumpilation_Sealed) == true;
    }
}
