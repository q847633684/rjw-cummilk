using Verse;

namespace BodyFluid.Data;

/// <summary>挤奶班次策略（提案 B：前奶 / 后奶时机决策）。</summary>
public enum MilkShiftMode : byte
{
    Any = 0,
    ForemilkHigh = 1,
    HindmilkLow = 2,
}

/// <summary>逐人：自挤手/机、被喂食、亲喂/挤奶优先侧。他人名单在 Comp。见 记忆库/要点.md。</summary>
public class MilkSettings : IExposable
{
    public bool allowSelfHand = true;
    public bool allowSelfMachine = true;
    public bool canBeFed = true;
    /// <summary>亲喂/主动吸奶近满度时偏向；非锁侧。</summary>
    public BreastSidePreference preferBreastfeedSide = BreastSidePreference.Auto;
    /// <summary>玩家点的挤/吸近满度时偏向；自动挤奶也 PreferHealthy。</summary>
    public BreastSidePreference preferMilkSide = BreastSidePreference.Auto;
    /// <summary>优先乳对：-1=自动；0=第一对… 非锁对，只影响扣池排序。</summary>
    public int preferPairIndex = -1;
    /// <summary>优先乳对的稳定父级 RJW 乳房 loadID：-1=自动（优先于 preferPairIndex）。</summary>
    public int preferPairLoadId = -1;
    /// <summary>自动挤奶班次策略：随时 / 偏前奶（≥70%）/ 偏后奶（25%~55%）。</summary>
    public MilkShiftMode milkShiftMode = MilkShiftMode.Any;

    public void ExposeData()
    {
        Scribe_Values.Look(ref allowSelfHand, "allowSelfHand", true, false);
        Scribe_Values.Look(ref allowSelfMachine, "allowSelfMachine", true, false);
        Scribe_Values.Look(ref canBeFed, "canBeFed", true, false);
        Scribe_Values.Look(ref preferBreastfeedSide, "BodyFluid.PreferBreastfeedSide", BreastSidePreference.Auto);
        Scribe_Values.Look(ref preferMilkSide, "BodyFluid.PreferMilkSide", BreastSidePreference.Auto);
        Scribe_Values.Look(ref preferPairIndex, "BodyFluid.PreferPairIndex", -1);
        Scribe_Values.Look(ref preferPairLoadId, "BodyFluid.PreferPairLoadId", -1);
        Scribe_Values.Look(ref milkShiftMode, "BodyFluid.MilkShiftMode", MilkShiftMode.Any);
    }

    public MilkSettings Copy()
    {
        return new MilkSettings
        {
            allowSelfHand = allowSelfHand,
            allowSelfMachine = allowSelfMachine,
            canBeFed = canBeFed,
            preferBreastfeedSide = preferBreastfeedSide,
            preferMilkSide = preferMilkSide,
            preferPairIndex = preferPairIndex,
            preferPairLoadId = preferPairLoadId,
            milkShiftMode = milkShiftMode
        };
    }
}
