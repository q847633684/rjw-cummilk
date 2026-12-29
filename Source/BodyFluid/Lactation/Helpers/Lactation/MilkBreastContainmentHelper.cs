using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>关着的吸乳泵：溢奶不外喷、不湿衣、不落地污物；满时靠乳房胀满 Hediff。</summary>
public static class MilkBreastContainmentHelper
{
    /// <summary>穿戴中吸乳泵且未开启自动抽。</summary>
    public static bool IsWornBreastPumpOff(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (NanoBodysuitUtility.IsNanoSuit(a)) continue;
            Comp_PortableBreastPump comp = a?.TryGetComp<Comp_PortableBreastPump>();
            if (comp == null || comp.AutoPump) continue;
            return true;
        }
        return false;
    }

    /// <summary>关泵时禁止对外溢奶表现（污物/湿衣/喷乳）。</summary>
    public static bool BlocksExternalMilkSpill(Pawn pawn)
        => IsWornBreastPumpOff(pawn);
}
