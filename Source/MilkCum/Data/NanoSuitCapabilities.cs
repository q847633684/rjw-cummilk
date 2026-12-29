using System;

namespace MilkCum.Milk.Data;

/// <summary>12.1 内置模块 XML 勾选清单：吸泵能力。</summary>
[Flags]
public enum NanoPumpFlags
{
    None = 0,
    Breast = 1 << 0,
    Cum = 1 << 1,
    Vagina = 1 << 2,
    All = Breast | Cum | Vagina
}

/// <summary>12.1 内置模块 XML 勾选清单：内置塞能力。</summary>
[Flags]
public enum NanoPlugFlags
{
    None = 0,
    Mouth = 1 << 0,
    Anus = 1 << 1,
    Vagina = 1 << 2,
    All = Mouth | Anus | Vagina
}

/// <summary>12.1 内置模块 XML 勾选清单：内腔灌入能力。</summary>
[Flags]
public enum NanoInfusionFlags
{
    None = 0,
    Mouth = 1 << 0,
    Vagina = 1 << 1,
    Anus = 1 << 2,
    Bladder = 1 << 3,
    Breasts = 1 << 4,
    All = Mouth | Vagina | Anus | Bladder | Breasts
}

/// <summary>12.1 内置模块 XML 勾选清单：开口能力（Genitals 与 Urethra 独立）。</summary>
[Flags]
public enum NanoOpeningFlags
{
    None = 0,
    Head = 1 << 0,
    Breasts = 1 << 1,
    Genitals = 1 << 2,
    Urethra = 1 << 3,
    Anus = 1 << 4,
    All = Head | Breasts | Genitals | Urethra | Anus
}

/// <summary>12.1 穿戴范围枚举（用于 XML ConfigErrors 防呆校验）。</summary>
public enum NanoPieceScope
{
    Auto = 0,
    FullBody = 1,
    Upper = 2,
    Lower = 3
}
