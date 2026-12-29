namespace MilkCum.Milk.SiblingBond;

/// <summary>成年同胞伴侣羁绊自动阶段（无玩家滑块）。</summary>
public enum SiblingBondStage
{
    None = 0,
    /// <summary>相依期：成年同胞 + 恋人/配偶。</summary>
    Basic = 1,
    /// <summary>羁绊期：满 60 日或互持钥且好感≥60。</summary>
    Bonded = 2,
    /// <summary>契约期：双生契约仪式或双生互锁。</summary>
    Contracted = 3,
    /// <summary>总开关关/关系暂停，保留存档。</summary>
    Suspended = 4,
}