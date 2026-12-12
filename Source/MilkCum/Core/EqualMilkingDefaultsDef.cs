using Verse;

namespace MilkCum.Core;

/// <summary>关键默认值 Def，供「从 Def 加载默认」使用；若 XML 未加载则用 GetBuiltinDefaults()。其他 mod 可 patch GetBuiltinDefaults 改内置值。</summary>
public class EqualMilkingDefaultsDef : Def
{
    // 基准泌乳天数（池模型 B_T / B_T_birth）
    public float baselineMilkDurationDays = 5f;
    public float birthInducedMilkDurationDays = 10f;
    /// <summary>流速倍率；默认 2 = 单次剂量约 1 日灌满。</summary>
    public float defaultFlowMultiplierForHumanlike = 2f;
    public bool allowMastitis = true;
    /// <summary>与玩法预设 /「标准」难度同档。</summary>
    public float mastitisBaseMtbDays = 18f;
    public float overFullnessRiskMultiplier = 1.5f;
    public float hygieneRiskMultiplier = 1f;
    // 耐受
    public bool allowToleranceAffectMilk = true;
    public float toleranceFlowImpactExponent = 1f;
    // 溢出与 AI
    public string overflowFilthDefName = "Filth_Vomit";
    public bool aiPreferHighFullnessTargets = true;

    /// <summary>内置默认值（XML 未加载时）；字段默认值即权威，勿在此重复抄字面量。</summary>
    public static EqualMilkingDefaultsDef GetBuiltinDefaults()
    {
        return new EqualMilkingDefaultsDef
        {
            defName = "EM_Defaults",
            label = "EM.DefaultsDefLabel"
        };
    }
}
