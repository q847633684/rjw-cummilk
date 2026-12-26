using System.Collections.Generic;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
using rjw;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_PawnAnatomy : CompProperties
{
    public CompProperties_PawnAnatomy()
    {
        compClass = typeof(Comp_PawnAnatomy);
    }
}

/// <summary>按 (parentLoadId, nodeDefName) 动态实例化的单个精细解剖节点状态。</summary>
public class AnatomyNodeInstance : IExposable
{
    public int parentLoadId;
    public string nodeDefName;
    public bool intact = true;
    public bool vasectomized;
    public float storedMl;
    public float assimilationHp;

    private AnatomyNodeDef _cachedDef;

    public AnatomyNodeDef Def => _cachedDef ??= string.IsNullOrEmpty(nodeDefName)
        ? null
        : DefDatabase<AnatomyNodeDef>.GetNamedSilentFail(nodeDefName);

    public void ExposeData()
    {
        Scribe_Values.Look(ref parentLoadId, "parentLoadId", -1);
        Scribe_Values.Look(ref nodeDefName, "nodeDefName");
        Scribe_Values.Look(ref intact, "intact", true);
        Scribe_Values.Look(ref vasectomized, "vasectomized", false);
        Scribe_Values.Look(ref storedMl, "storedMl", 0f);
        Scribe_Values.Look(ref assimilationHp, "assimilationHp", 0f);
    }
}

/// <summary>
/// 轻量解剖节点树组件（仅人形）：按实际存在的 RJW Penis / Vagina / Anus Hediff 的 loadID
/// 动态实例化与清理 XML AnatomyNodeDef；0 异性幽灵部位，双性单尿道统一指向唯一 MilkCum_Bladder。
/// </summary>
public class Comp_PawnAnatomy : ThingComp
{
    public const string NodeVasDeferens = "MilkCum_Node_VasDeferens";
    public const string NodeHymen = "MilkCum_Node_Hymen";
    public const string NodeLeftTestis = "MilkCum_Node_LeftTestis";
    public const string NodeRightTestis = "MilkCum_Node_RightTestis";
    public const string NodeUrethraMale = "MilkCum_Node_UrethraMale";
    public const string NodeUrethraFemale = "MilkCum_Node_UrethraFemale";

    private List<AnatomyNodeInstance> nodes = new List<AnatomyNodeInstance>();

    public Pawn Pawn => parent as Pawn;
    public IReadOnlyList<AnatomyNodeInstance> Nodes => nodes;
    public bool HasActiveNodes => nodes != null && nodes.Count > 0;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref nodes, "MilkCum.AnatomyNodes", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            nodes ??= new List<AnatomyNodeInstance>();
            if (Pawn != null && !Pawn.Dead && Pawn.RaceProps?.Humanlike == true)
                SyncFromRjwParts();
        }
    }

    static void ClearChamberIfPresent(Pawn pawn, MilkCum.Milk.Fluids.FluidInfusionChamber chamber)
    {
        var comp = MilkCum.Milk.Fluids.FluidInfusionUtility.TryGet(pawn, chamber);
        if (comp?.parent != null && pawn?.health != null)
            pawn.health.RemoveHediff(comp.parent);
    }

    public void SyncFromRjwParts()
    {
        nodes ??= new List<AnatomyNodeInstance>();
        Pawn pawn = Pawn;
        if (pawn?.health?.hediffSet == null || !pawn.RaceProps.Humanlike || pawn.Dead)
        {
            nodes.Clear();
            return;
        }

        List<Hediff> allParts;
        try
        {
            allParts = Genital_Helper.get_AllPartsHediffList(pawn);
        }
        catch
        {
            return;
        }
        if (allParts == null || allParts.Count == 0)
        {
            nodes.Clear();
            ClearChamberIfPresent(pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Womb);
            ClearChamberIfPresent(pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Anus);
            return;
        }

        var activeParents = new List<(int loadId, AnatomySexPartKind kind)>(4);
        bool hasPenis = false;
        bool hasVagina = false;
        bool hasAnus = false;
        for (int i = 0; i < allParts.Count; i++)
        {
            Hediff h = allParts[i];
            if (h == null) continue;
            if (Genital_Helper.is_penis(h))
            {
                activeParents.Add((h.loadID, AnatomySexPartKind.Penis));
                hasPenis = true;
            }
            else if (Genital_Helper.is_vagina(h))
            {
                activeParents.Add((h.loadID, AnatomySexPartKind.Vagina));
                hasVagina = true;
            }
            else if (Genital_Helper.is_anus(h))
            {
                activeParents.Add((h.loadID, AnatomySexPartKind.Anus));
                hasAnus = true;
            }
        }

        if (!hasVagina)
            ClearChamberIfPresent(pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Womb);
        if (!hasAnus)
            ClearChamberIfPresent(pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Anus);

        if (activeParents.Count == 0)
        {
            nodes.Clear();
            return;
        }

        var wanted = new HashSet<(int loadId, string defName)>();
        var defs = DefDatabase<AnatomyNodeDef>.AllDefsListForReading;
        for (int d = 0; d < defs.Count; d++)
        {
            AnatomyNodeDef def = defs[d];
            if (def == null || def.requiredSexPart == AnatomySexPartKind.None) continue;
            for (int p = 0; p < activeParents.Count; p++)
            {
                var ap = activeParents[p];
                if (ap.kind != def.requiredSexPart) continue;
                if (!AnatomyRoutingMath.ShouldActivateNode(true, def.disableWhenPenisPresent, hasPenis))
                    continue;
                var key = (ap.loadId, def.defName);
                wanted.Add(key);
                if (FindNodeIndex(ap.loadId, def.defName) < 0)
                {
                    nodes.Add(new AnatomyNodeInstance
                    {
                        parentLoadId = ap.loadId,
                        nodeDefName = def.defName,
                        intact = true
                    });
                }
            }
        }

        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            var inst = nodes[i];
            if (inst == null || string.IsNullOrEmpty(inst.nodeDefName) || !wanted.Contains((inst.parentLoadId, inst.nodeDefName)))
                nodes.RemoveAt(i);
        }
    }

    int FindNodeIndex(int parentLoadId, string defName)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && n.parentLoadId == parentLoadId && n.nodeDefName == defName)
                return i;
        }
        return -1;
    }

    public AnatomyNodeInstance GetNode(string nodeDefName, int? parentLoadId = null)
    {
        if (string.IsNullOrEmpty(nodeDefName) || nodes == null) return null;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n == null || n.nodeDefName != nodeDefName) continue;
            if (parentLoadId.HasValue && n.parentLoadId != parentLoadId.Value) continue;
            return n;
        }
        return null;
    }

    public void GetNodesOfDef(string nodeDefName, List<AnatomyNodeInstance> outList)
    {
        outList.Clear();
        if (string.IsNullOrEmpty(nodeDefName) || nodes == null) return;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && n.nodeDefName == nodeDefName)
                outList.Add(n);
        }
    }

    public bool IsAnyVasectomized()
    {
        if (nodes == null) return false;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && n.nodeDefName == NodeVasDeferens && n.vasectomized)
                return true;
        }
        return false;
    }

    public void SetAllVasectomized(bool value)
    {
        if (nodes == null) return;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && n.nodeDefName == NodeVasDeferens)
                n.vasectomized = value;
        }
    }

    public AnatomyNodeInstance GetActiveUrethraNode()
    {
        if (nodes == null) return null;
        AnatomyNodeInstance female = null;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n == null) continue;
            if (n.nodeDefName == NodeUrethraMale) return n;
            if (n.nodeDefName == NodeUrethraFemale) female = n;
        }
        return female;
    }

    public float GetActiveUrethraFlowCoeff()
    {
        bool hasMale = GetNode(NodeUrethraMale) != null;
        bool hasFemale = GetNode(NodeUrethraFemale) != null;
        AnatomyNodeDef maleDef = hasMale ? DefDatabase<AnatomyNodeDef>.GetNamedSilentFail(NodeUrethraMale) : null;
        AnatomyNodeDef femaleDef = hasFemale ? DefDatabase<AnatomyNodeDef>.GetNamedSilentFail(NodeUrethraFemale) : null;
        return AnatomyRoutingMath.ResolveActiveUrethraFlowCoeff(
            hasMale,
            hasFemale,
            maleDef?.flowCoeff ?? 0.8f,
            femaleDef?.flowCoeff ?? 1.0f);
    }

    public bool HasIntactHymen()
    {
        if (nodes == null) return false;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && n.nodeDefName == NodeHymen && n.intact)
                return true;
        }
        return false;
    }

    public bool BreakHymen(int? parentLoadId = null)
    {
        var hymen = GetNode(NodeHymen, parentLoadId);
        if (hymen == null || !hymen.intact) return false;
        hymen.intact = false;
        return true;
    }

    public bool RepairHymen(int? parentLoadId = null)
    {
        var hymen = GetNode(NodeHymen, parentLoadId);
        if (hymen == null || hymen.intact) return false;
        hymen.intact = true;
        return true;
    }

    /// <summary>综合各阴茎的左右睾丸完好状态与输精管结扎标记，返回精子活力倍率。</summary>
    public float GetTestisVitalityScale()
    {
        if (nodes == null || nodes.Count == 0) return 1f;
        bool hasAnyTestis = false;
        bool anyLeftIntact = false;
        bool anyRightIntact = false;
        bool anyVas = false;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n == null) continue;
            if (n.nodeDefName == NodeLeftTestis)
            {
                hasAnyTestis = true;
                if (n.intact) anyLeftIntact = true;
            }
            else if (n.nodeDefName == NodeRightTestis)
            {
                hasAnyTestis = true;
                if (n.intact) anyRightIntact = true;
            }
            else if (n.nodeDefName == NodeVasDeferens && n.vasectomized)
            {
                anyVas = true;
            }
        }
        if (!hasAnyTestis) return anyVas ? 0f : 1f;
        return AnatomyRoutingMath.ComputeTestisVitalityScale(anyLeftIntact, anyRightIntact, anyVas);
    }

    /// <summary>综合左右卵巢完好状态返回生育力缩放（双侧均缺 0 / 单侧 0.65 / 双侧完好 1.0）。</summary>
    public float GetOvaryFertilityScale()
    {
        if (nodes == null || nodes.Count == 0) return 1f;
        bool hasAny = false;
        bool leftOk = false;
        bool rightOk = false;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n == null) continue;
            if (n.nodeDefName == "MilkCum_Node_LeftOvary") { hasAny = true; if (n.intact) leftOk = true; }
            else if (n.nodeDefName == "MilkCum_Node_RightOvary") { hasAny = true; if (n.intact) rightOk = true; }
        }
        if (!hasAny) return 1f;
        return AnatomyRoutingMath.ComputeTestisVitalityScale(leftOk, rightOk, false);
    }

    /// <summary>返回当前孕期子宫容量上限（mL）。</summary>
    public float GetCurrentUterusCapacityMl()
        => MilkCum.Milk.Fluids.FluidInfusionUtility.GetChamberCapacityMl(Pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Womb);
}

/// <summary>Comp_PawnAnatomy 瞬态缓存（按 pawn.thingIDNumber 索引；读档/新局由 EmTransientCache.ClearAll 清空）。</summary>
public static class PawnAnatomyUtility
{
    static readonly Dictionary<int, Comp_PawnAnatomy> Cache = new Dictionary<int, Comp_PawnAnatomy>();

    public static Comp_PawnAnatomy GetAnatomyComp(this Pawn pawn)
    {
        if (pawn == null || pawn.thingIDNumber == 0 || pawn.RaceProps?.Humanlike != true)
            return null;
        if (Cache.TryGetValue(pawn.thingIDNumber, out Comp_PawnAnatomy cached) && cached?.parent == pawn)
            return cached;
        Comp_PawnAnatomy comp = pawn.GetComp<Comp_PawnAnatomy>();
        if (comp != null)
            Cache[pawn.thingIDNumber] = comp;
        return comp;
    }

    public static void ClearTransientCaches()
    {
        Cache.Clear();
    }
}
