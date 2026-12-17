using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>关着的吸乳泵、胸部密封衣/乳胶：溢奶不外喷、不湿衣、不落地污物；满时靠乳房胀满 Hediff。</summary>
public static class MilkBreastContainmentHelper
{
    /// <summary>穿戴中吸乳泵且未开启自动抽。</summary>
    public static bool IsWornBreastPumpOff(Pawn pawn)
    {
        Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        Comp_PortableBreastPump comp = pump?.TryGetComp<Comp_PortableBreastPump>();
        return comp != null && !comp.AutoPump;
    }

    /// <summary>躯干覆盖且带 <see cref="Comp_ApparelFluidSeal"/> 的穿戴（乳胶密封款、体液密封衣等）。</summary>
    public static bool WearsTorsoBreastFluidSeal(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a?.TryGetComp<Comp_ApparelFluidSeal>() == null) continue;
            if (CoversTorso(a.def)) return true;
        }
        return false;
    }

    static bool CoversTorso(ThingDef def)
    {
        var groups = def.apparel?.bodyPartGroups;
        if (groups == null) return false;
        for (int i = 0; i < groups.Count; i++)
        {
            if (groups[i] == BodyPartGroupDefOf.Torso) return true;
        }
        return false;
    }

    /// <summary>关泵或胸部密封衣封住时，禁止对外溢奶表现（污物/湿衣/喷乳）。</summary>
    public static bool BlocksExternalMilkSpill(Pawn pawn)
        => IsWornBreastPumpOff(pawn) || WearsTorsoBreastFluidSeal(pawn);

    /// <summary>开着泵时溢奶可导入捕集缓冲并装瓶（密封衣+开泵口径）。</summary>
    public static bool CanRouteOverflowToActivePumpCapture(Pawn pawn)
    {
        Comp_PortableBreastPump comp = Comp_PortableBreastPump.GetWornBreastPump(pawn)
            ?.TryGetComp<Comp_PortableBreastPump>();
        return comp != null && comp.AutoPump;
    }
}