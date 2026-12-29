namespace MilkCum.Milk.Data;

/// <summary>指定窗：亲喂/挤奶优先侧。Auto=满度选侧（平手先左）。非锁侧。</summary>
public enum BreastSidePreference : byte
{
    Auto = 0,
    Left = 1,
    Right = 2
}

/// <summary>单次扣池侧偏好；自动挤奶 AI 不传（仍健康对优先）。</summary>
public struct DrainSideOptions
{
    /// <summary>同对满度接近时偏向左/右。</summary>
    public BreastSidePreference SidePreference;

    /// <summary>同对有一侧炎时优先健侧（成人吸/胸接触）。</summary>
    public bool PreferHealthy;

    /// <summary>护理等：这些 key 优先扣（可无视同对满度顺序）。</summary>
    public System.Collections.Generic.ICollection<string> PriorityKeys;

    /// <summary>工单挤奶：仅扣优先一侧，余量留在对侧。</summary>
    public bool SingleSideOnly;

    /// <summary>护理手动排压：允许对乳头缺失侧执行低效（25%）手动排压以缓解胀痛。</summary>
    public bool AllowMissingNippleManualRelief;

    public static DrainSideOptions Default => default;

    /// <summary>玩家挤奶偏好 + 同对健侧优先（自动/手挤共用）。</summary>
      public static DrainSideOptions ForMilking(BreastSidePreference prefer)
        => new() { SidePreference = prefer, PreferHealthy = true, SingleSideOnly = true };

    public static DrainSideOptions PreferHealthySides()
        => new() { PreferHealthy = true };

    public static DrainSideOptions WithPriorityKeys(System.Collections.Generic.ICollection<string> keys)
        => new() { PriorityKeys = keys };

    public static DrainSideOptions ForManualRelief(System.Collections.Generic.ICollection<string> keys)
        => new() { PriorityKeys = keys, AllowMissingNippleManualRelief = true };
}
