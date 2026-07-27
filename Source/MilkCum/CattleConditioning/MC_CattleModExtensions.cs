using System.Collections.Generic;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>Human Cattle 同源：畜化/泌乳严重度上限与「崩溃阶段」联动表（数据在 Def XML）。</summary>
public class MC_SeverityIncreaseRestrictions : DefModExtension
{
	public List<MC_LimitBreak> limitBreaks;
}

public class MC_LimitBreak
{
	public int limit;
	public int breaker;
}

/// <summary>Human Cattle 同源：按畜化阶段限制泌乳 Hediff 的 fertilityFactor 下限。</summary>
public class MC_LactationFertilityFactorMax : DefModExtension
{
	public List<MC_FertilityFactorMaxStage> stages;
}

public class MC_FertilityFactorMaxStage
{
	public int stage;
	public float max;
}

/// <summary>牛铃：与 HC LactationSeverityPerDayMinimum 相同用途（MilkingSeverity 检测 def 上是否有本扩展）。</summary>
public class MC_LactationSeverityPerDayMinimum : DefModExtension
{
	public List<HediffDef> hediffDefs;
	public float minSeverityChange;
}

/// <summary>Human Cattle 同源：高畜化阶段禁用部分 Thought（由 ThoughtUtility Postfix 读取）。</summary>
public class MC_DisableAtHediffStage : DefModExtension
{
	public enum Mode
	{
		Default,
		PositiveOnly,
		NegativeOnly
	}

	public HediffDef hediffDef;
	public int? minStageIndex;
	public int? maxStageIndex;
	public Mode mode = Mode.Default;
}
