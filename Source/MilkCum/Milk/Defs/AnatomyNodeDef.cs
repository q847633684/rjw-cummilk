using System.Collections.Generic;
using Verse;

namespace MilkCum.Milk.Defs;

/// <summary>RJW 宿主性器官种类，用于 Comp_PawnAnatomy 动态实例化对应 XML 精细器官树。</summary>
public enum AnatomySexPartKind
{
    None = 0,
    Penis = 1,
    Vagina = 2,
    Anus = 3,
    Breast = 4
}

/// <summary>
/// 精细生殖/肛周器官树节点定义（不占 BodyPartDef，0 异性幽灵部位）。
/// 由 Comp_PawnAnatomy 按每个实际存在的 RJW SexPart Hediff 的 parentLoadID 动态实例化。
/// </summary>
public class AnatomyNodeDef : Def
{
    public string parentNode;
    public AnatomySexPartKind requiredSexPart = AnatomySexPartKind.None;
    public string hostBodyPart = "Genitals";
    public string partRole = "node";
    public string side;
    public float maxHp = 8f;
    public float sensitivity = 1f;
    public float bleedMult = 0.4f;
    public float flowCoeff = 1f;
    public float capacityMl = 0f;
    public float comfortMl = 0f;
    public float maxStretchMl = 0f;
    public float pregnancyMaxMl = 0f;
    public List<string> acceptedFluids = new List<string>();
    public bool canRegrow = true;
    public bool isUrethraBranch = false;
    public bool disableWhenPenisPresent = false;
    public string linkedChamberBodyPart;
}
