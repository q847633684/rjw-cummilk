using System.Collections.Generic;
using Cumpilation;
using Cumpilation.Gathering;
using MilkCum.Core;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸精泵属性。按阴茎精液产能持续装瓶。见 记忆库/逻辑.md §12.17。</summary>
public class CompProperties_PortableCumPump : CompProperties_PortableGenitalPumpBase
{
    public CompProperties_PortableCumPump()
    {
        compClass = typeof(Comp_PortableCumPump);
    }
}

/// <summary>便携吸精泵：按阴茎可收集流体产能（FluidAmount 只读）装瓶。见 记忆库/逻辑.md §12.17。</summary>
[StaticConstructorOnStartup]
public class Comp_PortableCumPump : Comp_PortableGenitalPumpBase
{
    protected override string AutoScribeKey => "MilkCum.PortableCumPumpAuto";
    protected override string StoredScribeKey => "MilkCum.PortableCumPumpStored";
    protected override string KeyPrefix => "MilkCum.PortableCumPump";

    static Texture2D _gizmoIcon;
    protected override Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableCumPump", reportFailure: false)
            ?? BaseContent.BadTex;

    /// <summary>
    /// Oscillation 联动（仅 EnableOscillationMechanics 开启）：
    /// 常规模式下 Cumpilation_Drained 达到阈值（默认 0.55）自动暂停，避免进入 empty/hurtful 惩罚；
    /// 带锁强榨模式忽略该阈值。真实高潮触发时由 SatisfyPersonal 原生结算涨精清零与透支 +0.15。
    /// </summary>
    protected override bool ShouldPauseForFatigue(Pawn wearer, bool forcedActive)
    {
        if (forcedActive) return false;
        if (wearer?.health?.hediffSet == null) return false;
        if (Cumpilation.Settings.EnableOscillationMechanics
            && (!wearer.IsAnimal() || Cumpilation.Settings.EnableOscillationMechanicsForAnimals))
        {
            Hediff drained = wearer.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_Drained);
            return drained != null && drained.Severity >= BaseProps.normalMaxDrainedSeverity;
        }
        return MilkCum.Milk.Helpers.GenitalStateSync.IsInRefractoryCooldown(wearer);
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
