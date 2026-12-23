using MilkCum.Milk.Helpers;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>睾丸状态（非 SexPart）：实时精子活力 %、结扎标记、映射显示 RJW 预期单次排精量。</summary>
public class Hediff_MilkCumGenitalTestes : Hediff
{
    public bool vasectomized;

    public override bool ShouldRemove => false;
    public override bool TryMergeWith(Hediff other) => false;

    public override bool Visible =>
        base.Visible && GenitalStateSync.IsGenitalStateVisible(pawn, isMalePart: true);

    public override string TipStringExtra
    {
        get
        {
            string tip = GenitalStateSync.BuildTestesTip(pawn, this);
            return string.IsNullOrEmpty(tip) ? base.TipStringExtra : tip;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref vasectomized, "MilkCum.Genital.Vasectomized", false);
    }
}

/// <summary>阴茎状态（非 SexPart）：不应期 CD、连射计数、通道/泵/贞操笼状态。</summary>
public class Hediff_MilkCumGenitalPenisState : Hediff
{
    const int StreakWindowTicks = 15000; // 6 游戏时
    const int BaseRefractoryTicks = 750; // ~18 游戏分钟

    public int refractoryUntilTick = -1;
    public int streakCount;
    public int lastOrgasmTick = -1;

    public bool IsRefractoryNow =>
        Find.TickManager != null && refractoryUntilTick > Find.TickManager.TicksGame;

    public int RemainingRefractoryTicks =>
        IsRefractoryNow ? refractoryUntilTick - Find.TickManager.TicksGame : 0;

    public override bool ShouldRemove => false;
    public override bool TryMergeWith(Hediff other) => false;

    public override bool Visible =>
        base.Visible && GenitalStateSync.IsGenitalStateVisible(pawn, isMalePart: true);

    public void NotifyOrgasm(Pawn p, bool forcedPump)
    {
        int now = Find.TickManager?.TicksGame ?? 0;
        if (lastOrgasmTick >= 0 && now - lastOrgasmTick <= StreakWindowTicks)
            streakCount = Mathf.Min(streakCount + 1, 20);
        else
            streakCount = 1;
        lastOrgasmTick = now;

        float mult = 1f + 0.25f * Mathf.Min(streakCount - 1, 6);
        if (p != null)
        {
            int age = SexUtility.ScaleToHumanAge(p);
            if (age > 45)
                mult *= Mathf.Clamp(1f + (age - 45) * 0.015f, 1f, 1.6f);
            float health = p.health?.summaryHealth?.SummaryHealthPercent ?? 1f;
            if (health < 0.85f)
                mult *= Mathf.Clamp(1.3f - health * 0.35f, 1f, 1.4f);
            if (xxx.is_nympho(p))
                mult *= 0.6f;
            Need_Sex sexNeed = p.needs?.TryGetNeed<Need_Sex>();
            if (sexNeed != null && sexNeed.CurLevel < 0.25f)
                mult *= 0.75f;
        }
        if (forcedPump)
            mult *= 0.5f;

        int cdTicks = Mathf.Clamp(Mathf.RoundToInt(BaseRefractoryTicks * mult), 250, 3750);
        refractoryUntilTick = now + cdTicks;
    }

    public override string TipStringExtra
    {
        get
        {
            string tip = GenitalStateSync.BuildPenisStateTip(pawn, this);
            return string.IsNullOrEmpty(tip) ? base.TipStringExtra : tip;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref refractoryUntilTick, "MilkCum.Genital.RefractoryUntil", -1);
        Scribe_Values.Look(ref streakCount, "MilkCum.Genital.StreakCount", 0);
        Scribe_Values.Look(ref lastOrgasmTick, "MilkCum.Genital.LastOrgasmTick", -1);
    }
}

/// <summary>外阴状态（非 SexPart）：联动 Cumpilation_Wet 湿润度、RJW 潮吹液输出映射与外口封堵。</summary>
public class Hediff_MilkCumGenitalVulva : Hediff
{
    public override bool ShouldRemove => false;
    public override bool TryMergeWith(Hediff other) => false;

    public override bool Visible =>
        base.Visible && GenitalStateSync.IsGenitalStateVisible(pawn, isMalePart: false);

    public override string TipStringExtra
    {
        get
        {
            string tip = GenitalStateSync.BuildVulvaTip(pawn, this);
            return string.IsNullOrEmpty(tip) ? base.TipStringExtra : tip;
        }
    }
}

/// <summary>阴道状态（非 SexPart）：汇总 Cumpilation_Cumflation 供体来源清单、封口与受孕就绪提示。</summary>
public class Hediff_MilkCumGenitalVagina : Hediff
{
    public override bool ShouldRemove => false;
    public override bool TryMergeWith(Hediff other) => false;

    public override bool Visible =>
        base.Visible && GenitalStateSync.IsGenitalStateVisible(pawn, isMalePart: false);

    public override string TipStringExtra
    {
        get
        {
            string tip = GenitalStateSync.BuildVaginaTip(pawn, this);
            return string.IsNullOrEmpty(tip) ? base.TipStringExtra : tip;
        }
    }
}
