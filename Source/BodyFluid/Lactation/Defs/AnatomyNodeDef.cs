using Verse;

namespace BodyFluid.Lactation;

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
    public AnatomySexPartKind requiredSexPart = AnatomySexPartKind.None;
    public float maxHp = 8f;
    public float sensitivity = 1f;
    public float flowCoeff = 1f;
    public bool canRegrow = true;
    public bool disableWhenPenisPresent = false;
    /// <summary>预留：睾丸/卵巢默认直径（cm）。0 表示本节点不使用直径。</summary>
    public float defaultDiameterCm;
    /// <summary>预留：阴囊默认松弛。0 表示本节点不使用松弛。</summary>
    public float defaultSlack;

    public override System.Collections.Generic.IEnumerable<string> ConfigErrors()
    {
        foreach (string err in base.ConfigErrors())
            yield return err;
        if (defaultDiameterCm < 0f)
            yield return defName + " defaultDiameterCm must be >= 0.";
        if (defaultSlack < 0f)
            yield return defName + " defaultSlack must be >= 0.";
    }
}
