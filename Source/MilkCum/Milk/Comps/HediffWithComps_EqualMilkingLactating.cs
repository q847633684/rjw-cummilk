using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using rjw;

public partial class HediffWithComps_EqualMilkingLactating : HediffWithComps
{

    /// <summary>Granularity: 4 steps per severity (0.25). Stage table covers 0..MaxSeverityForStages; higher severity uses last stage. maxSteps=81, count=162; if future allows severity>20 (e.g. large dose), display stays at last stage—not a bug, just a note.</summary>
    private const int SeverityStepsPerUnit = 4;
    private const int MaxSeverityForStages = 20;
    private HediffStage[] hediffStages;
    private HediffStage vanillaStage;
    private bool isDirty = true;
    public override HediffStage CurStage => GetCurStage();
    public override int CurStageIndex
    {
        get
        {
            try
            {
                // 与 GetCurStage 同口径：不可挤奶类人走 vanilla 档
                if (!pawn.IsMilkable() && pawn.RaceProps.Humanlike)
                    return 0;
                var comp = pawn.CompEquallyMilkable();
                int raw = GetStageIndex(this.Severity, (comp?.Fullness ?? 0f) >= Mathf.Max(0.01f, comp?.maxFullness ?? 1f));
                // 信息卡/原版会用 CurStageIndex 访问 def.stages[index]，必须落在 [0, def.stages.Count-1]，否则闪退
                if (def.stages == null || def.stages.Count == 0)
                    return 0;
                return Mathf.Min(raw, def.stages.Count - 1);
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[MilkCum] CurStageIndex failed for {pawn?.LabelShort}: {ex.Message}", Gen.HashCombineInt(pawn?.thingIDNumber ?? 0, 0x4C53));
                return 0;
            }
        }
    }
    public override void PostTick()
    {
        if (isDirty)
        {
            isDirty = false;
            this.GenStages();
        }
        base.PostTick();
        // 放在 base 之后：本 tick 内 CompPostTick 可能改 Severity，收尾再钳制
        if (!pawn.IsMilkable() && pawn.RaceProps.Humanlike && this.Severity > 1f)
            this.Severity = 0.9999f;
    }
    public override bool TryMergeWith(Hediff other)
    {
        if (other == null || other.def != this.def)
            return false;
        this.Severity += other.Severity;
        // 大剂量合并（≥1）：阶段表按整档显示「永久」等，对齐到整数档。
        // 会抹掉原有小数进度（如 1.75→合并 1 → Floor(2.75)=2）；小剂量合并不 Floor，保留进度。
        if (other.Severity >= 1f)
            this.Severity = Mathf.Floor(this.Severity);
        if (other.Severity >= 1f || this.Severity >= 1f)
            this.ageTicks = 0;
        // 水池模型：合并 Severity 同步进 L；记录实际并入量供 Postfix 用 targetΔs−actual 校正
        if (comps != null)
        {
            foreach (var c in comps)
                if (c is HediffComp_EqualMilkingLactating comp)
                {
                    comp.RecordAndApplyDrugMerge(other.Severity);
                    break;
                }
        }
        return true;
    }
    public void SetDirty()
    {
        isDirty = true;
    }
    private HediffComp_EqualMilkingLactating LactatingComp => this.TryGetComp<HediffComp_EqualMilkingLactating>();

    public void OnGathered()
    {
        if (this.Severity < 1f)
            this.Severity = Mathf.Min(1f, this.Severity + 0.5f); // 挤奶时最多推到 1，不直接变永久；永久=成瘾且满足需求不衰减
        LactatingComp?.AddMilkingLStimulus();
    }
    public void OnGathered(float fullness)
    {
        // 吸奶扣掉的池量不是严重度。未满 1 时最多推到 1，已经 ≥1 不再累加。
        if (this.Severity < 1f)
            this.Severity = Mathf.Min(1f, this.Severity + Mathf.Max(0f, fullness));
        LactatingComp?.AddMilkingLStimulus();
    }
    /// <summary>挤奶/吸奶后按被扣量的池侧添加喷乳反射刺激（仅被操作的该侧 R 升高）。stimulusMult 供挤奶台温和/强力。</summary>
    public void OnGatheredLetdownByKeys(IEnumerable<string> drainedKeys, float stimulusMult = 1f)
    {
        if (drainedKeys == null) return;
        var comp = LactatingComp;
        foreach (string key in drainedKeys)
            comp?.AddLetdownReflexStimulus(key, stimulusMult);
    }
    public override bool Visible => pawn.IsMilkable() || pawn.RaceProps.Humanlike;
}
