using BodyFluid.Core;
using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using rjw;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public partial class HediffWithComps_BodyFluidLactating : HediffWithComps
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
                if (pawn == null || (!pawn.IsMilkable() && pawn.RaceProps.Humanlike))
                    return 0;
                var comp = pawn.Comp_BodyFluidMilkable();
                int raw = GetStageIndex(this.Severity, (comp?.Fullness ?? 0f) >= Mathf.Max(0.01f, comp?.maxFullness ?? 1f));
                // 信息卡/原版会用 CurStageIndex 访问 def.stages[index]，必须落在 [0, def.stages.Count-1]，否则闪退
                if (def.stages == null || def.stages.Count == 0)
                    return 0;
                return Mathf.Min(raw, def.stages.Count - 1);
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[BodyFluid] CurStageIndex failed for {pawn?.LabelShort}: {ex.Message}", Gen.HashCombineInt(pawn?.thingIDNumber ?? 0, 0x4C53));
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
        if (pawn != null && !pawn.IsMilkable() && pawn.RaceProps.Humanlike && this.Severity > 1f)
            this.Severity = 0.9999f;
    }
    public override bool TryMergeWith(Hediff other)
    {
        if (other == null || other.def != this.def)
            return false;
        float severityBefore = this.Severity;
        this.Severity += other.Severity;
        if (this.Severity > 3f)
            this.Severity = 3f;
        if (other.Severity >= 1f || this.Severity >= 1f)
            this.ageTicks = 0;
        // 只合并 Severity，不加 U。记录合并前数值供补药结算。
        LactatingComp?.RecordAndApplyDrugMerge(other.Severity, severityBefore);
        return true;
    }
    public void SetDirty()
    {
        isDirty = true;
    }
    private HediffComp_BodyFluidLactating LactatingComp => this.TryGetComp<HediffComp_BodyFluidLactating>();

    public void OnGathered()
    {
        LactatingComp?.NotifySuckStimulus(0.35f);
    }
    public void OnGathered(float fullness)
    {
        LactatingComp?.NotifySuckStimulus(Mathf.Clamp(fullness, 0f, 0.35f));
    }
    /// <summary>
    /// 挤奶/吸奶后按被扣量的池侧添加喷乳反射刺激。
    /// 双池玩法 3（物理隔离、神经连通）：本侧 +100% 刺激，同对对侧同步获得 +40% 催产素伴随反射；
    /// 若对侧当前高水位（≥85% 适应基础容量）且未被密封阻挡，则轻微伴随渗奶（走湿衣/乳垫吸收）。
    /// </summary>
    public void OnGatheredLetdownByKeys(IEnumerable<string> drainedKeys, float stimulusMult = 1f)
    {
        if (drainedKeys == null) return;
        var comp = LactatingComp;
        var milk = pawn?.Comp_BodyFluidMilkable();
        var drainedSet = new HashSet<string>();
        foreach (string key in drainedKeys)
        {
            if (string.IsNullOrEmpty(key)) continue;
            drainedSet.Add(key);
            comp?.AddLetdownReflexStimulus(key, stimulusMult);
        }
        if (drainedSet.Count == 0 || milk == null || comp == null) return;
        var entries = milk.OpBreastPoolEntries();
        if (entries == null || entries.Count < 2) return;
        float adaptMult = milk.GetAdaptationCapacityMultiplier();
        bool spillBlocked = MilkBreastContainmentHelper.BlocksExternalMilkSpill(pawn);
        foreach (string key in drainedSet)
        {
            int pairIndex = -1;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Key == key) { pairIndex = entries[i].PairIndex; break; }
            }
            if (pairIndex < 0) continue;
            for (int i = 0; i < entries.Count; i++)
            {
                var other = entries[i];
                if (other.PairIndex != pairIndex || other.Key == key || drainedSet.Contains(other.Key)) continue;
                comp.AddLetdownReflexStimulus(other.Key, stimulusMult * 0.4f);
                if (!spillBlocked && other.Capacity > 1e-4f)
                {
                    float sideCap = other.Capacity * milk.GetSideAdaptationMultiplier(other.Key, other.Capacity, adaptMult);
                    if (milk.GetFullnessForKey(other.Key) >= sideCap * 0.85f)
                        milk.DepositOverflowFilth(PoolModelConstants.OverflowFilthThreshold * 0.35f, applyWetShirt: true);
                }
            }
        }
        BodyFluid.Latex.LatexDualResonanceHelper.NotifyDualSympatheticLetdown(pawn, stimulusMult);
    }
    public override bool Visible => pawn != null && (pawn.IsMilkable() || pawn.RaceProps.Humanlike);
}
