using System.Collections.Generic;
using Cumpilation;
using Cumpilation.Gathering;
using MilkCum.Core;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸精泵：按阴茎可收集流体产能（FluidAmount 只读）装瓶。见 记忆库/逻辑.md §12.17。</summary>
[StaticConstructorOnStartup]
public class Comp_PortableCumPump : Comp_PortableGenitalPumpBase
{
    protected override string AutoScribeKey => "MilkCum.PortableCumPumpAuto";
    protected override string StoredScribeKey => "MilkCum.PortableCumPumpStored";
    protected override string KeyPrefix => "MilkCum.PortableCumPump";

    protected override bool IsLockedPumpDef()
        => parent?.def != null
            && MilkCumDefOf.MilkCum_LockedPortableCumPump != null
            && parent.def == MilkCumDefOf.MilkCum_LockedPortableCumPump;

    static Texture2D _gizmoIcon;
    protected override Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableCumPump", reportFailure: false)
            ?? BaseContent.BadTex;

    /// <summary>
    /// Oscillation 联动（仅 EnableOscillationMechanics 开启）：抽精会释放涨精（BlueBalls）压力。
    /// 产能倍率已由 RJW 阴茎 partFluidMultiplier（BlueBalls ×1–4、Drained ×0.1–1）体现，此处不重复乘。
    /// </summary>
    protected override void OnPumpingTick(Pawn wearer, float hours, float health)
    {
        if (!Cumpilation.Settings.EnableOscillationMechanics) return;
        if (wearer?.health?.hediffSet == null) return;
        if (wearer.IsAnimal() && !Cumpilation.Settings.EnableOscillationMechanicsForAnimals) return;

        Hediff blueBalls = wearer.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_BlueBalls);
        if (blueBalls == null || blueBalls.Severity <= 0f) return;

        // 每游戏时释放 0.15 涨精严重度（满 1.0 约 6–7 小时抽空）。
        float relief = 0.15f * hours * health;
        blueBalls.Severity = Mathf.Max(0f, blueBalls.Severity - relief);
    }

    protected override float SampleFluid(Pawn wearer, out SexFluidDef primaryFluid)
    {
        primaryFluid = null;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(wearer);
        if (genitalBpr == null) return 0f;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(wearer, genitalBpr);
        if (parts == null) return 0f;

        float bestAmt = -1f;
        float sum = 0f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h is not ISexPartHediff isp || !Genital_Helper.is_penis(h)) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            SexFluidDef fluid = comp?.Fluid ?? DefOfs.Cum;
            if (fluid == null || !GatheringUtility.TryGetItemStep(fluid, out _, out _)) continue;
            float amt = Mathf.Max(0f, comp?.FluidAmount ?? 0f);
            if (amt <= 0f) continue;
            sum += amt;
            if (amt > bestAmt)
            {
                bestAmt = amt;
                primaryFluid = fluid;
            }
        }
        return sum;
    }
}
