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

    /// <summary>设计原则 5：stages 由 XML 移除，此处 C# 动态生成；capMods 在 GenStage 内设置（当前 Clear 由 BodyFluid_LactatingGain 等独立 Hediff 提供能力），避免与 Def 静态阶段冲突。</summary>
    private void GenStages()
    {
        int maxSteps = MaxSeverityForStages * SeverityStepsPerUnit + 1;
        int count = maxSteps * 2;
        if (hediffStages == null || hediffStages.Length != count)
            hediffStages = new HediffStage[count];
        bool isPermanent = this.TryGetComp<HediffComp_BodyFluidLactating>()?.IsPermanentLactation ?? false;
        for (int i = 0; i < maxSteps; i++)
        {
            float severity = (float)i / SeverityStepsPerUnit;
            GenStage(ref hediffStages[i * 2], severity, false, isPermanent);
            GenStage(ref hediffStages[i * 2 + 1], severity, true, isPermanent);
        }
        this.vanillaStage = new HediffStage { fertilityFactor = 0.05f };
    }
    /// <summary>Stage 名留空；「永久 · 满度%」只由 CompLabelInBracketsExtra 显示，避免与 stage.label 重复。</summary>
    private void GenStage(ref HediffStage stage, float severity, bool isFull, bool isPermanentLactation)
    {
        _ = isPermanentLactation;
        if (stage == null) { stage = new HediffStage(); }
        stage.label = "";
        // 额外饥饿/能量由 UpdateMilkPools 按实际产奶量结算，此处不再用 offset 增加饥饿
        stage.hungerRateFactorOffset = 0f;
        stage.fertilityFactor = pawn != null
            ? LactationPhysiologyHelper.GetLactationFertilityFactor(pawn)
            : BodyFluidSettings.LactationStageFertilityFactor;
        if (stage.capMods != null) stage.capMods.Clear();
    }
    private int GetStageIndex(float severity, bool isFull)
    {
        int maxStep = MaxSeverityForStages * SeverityStepsPerUnit;
        int step = Mathf.Min((int)(severity * SeverityStepsPerUnit), maxStep);
        return step * 2 + (isFull ? 1 : 0);
    }
    private HediffStage GetCurStage()
    {
        try
        {
            if (this.hediffStages == null || this.hediffStages.Length == 0 || this.hediffStages[0] == null)
                GenStages();
            if (hediffStages == null || hediffStages.Length == 0)
                return vanillaStage ?? (vanillaStage = new HediffStage { fertilityFactor = 0.05f });
            // 只读：Severity 钳制见 PostTick，避免 UI/信息卡 getter 写副作用
            if (pawn == null || (!pawn.IsMilkable() && pawn.RaceProps.Humanlike))
                return vanillaStage ?? (vanillaStage = new HediffStage { fertilityFactor = 0.05f });
            var comp = pawn.Comp_BodyFluidMilkable();
            int raw = GetStageIndex(this.Severity, (comp?.Fullness ?? 0f) >= Mathf.Max(0.01f, comp?.maxFullness ?? 1f));
            int idx = Mathf.Clamp(raw, 0, hediffStages.Length - 1);
            HediffStage stage = hediffStages[idx];
            if (stage != null)
                stage.fertilityFactor = LactationPhysiologyHelper.GetLactationFertilityFactor(pawn);
            return stage;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] GetCurStage failed for {pawn?.LabelShort}: {ex.Message}", Gen.HashCombineInt(pawn?.thingIDNumber ?? 0, 0x4753));
            return vanillaStage ?? (vanillaStage = new HediffStage { fertilityFactor = 0.05f });
        }
    }
}
