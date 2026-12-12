using System.Collections.Generic;
using MilkCum.Core;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸阴泵：按阴道 GirlCum 湿润产能（FluidAmount 只读）装 MilkCum_GirlCum。见 记忆库/逻辑.md §12.17。</summary>
[StaticConstructorOnStartup]
public class Comp_PortableVaginaPump : Comp_PortableGenitalPumpBase
{
    static SexFluidDef _girlCum;
    static SexFluidDef GirlCumFluid =>
        _girlCum ??= DefDatabase<SexFluidDef>.GetNamedSilentFail("GirlCum");

    protected override string AutoScribeKey => "MilkCum.PortableVaginaPumpAuto";
    protected override string StoredScribeKey => "MilkCum.PortableVaginaPumpStored";
    protected override string KeyPrefix => "MilkCum.PortableVaginaPump";

    protected override bool IsLockedPumpDef()
        => parent?.def != null
            && MilkCumDefOf.MilkCum_LockedPortableVaginaPump != null
            && parent.def == MilkCumDefOf.MilkCum_LockedPortableVaginaPump;

    static Texture2D _gizmoIcon;
    protected override Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableVaginaPump", reportFailure: false)
            ?? BaseContent.BadTex;

    protected override float SampleFluid(Pawn wearer, out SexFluidDef fluid)
    {
        fluid = GirlCumFluid;
        if (fluid == null) return 0f;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(wearer);
        if (genitalBpr == null) return 0f;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(wearer, genitalBpr);
        if (parts == null) return 0f;

        float sum = 0f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h is not ISexPartHediff isp || !Genital_Helper.is_vagina(h)) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp?.Fluid != fluid) continue;
            sum += Mathf.Max(0f, comp.FluidAmount);
        }
        return sum;
    }
}
