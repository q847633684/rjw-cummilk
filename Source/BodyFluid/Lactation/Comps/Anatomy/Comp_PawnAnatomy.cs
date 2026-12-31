using System.Collections.Generic;
using BodyFluid.Compat;
using RimWorld;
using rjw;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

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
    /// <summary>本节点直径（cm）。0 表示尚未写入，读取时回落到 Def 默认。</summary>
    public float diameterCm;
    /// <summary>阴囊松弛。0 表示尚未写入，读取时回落到 Def 默认。</summary>
    public float slack;
    public bool sizeRolled;

    private AnatomyNodeDef _cachedDef;

    public AnatomyNodeDef Def => _cachedDef ??= string.IsNullOrEmpty(nodeDefName)
        ? null
        : DefDatabase<AnatomyNodeDef>.GetNamedSilentFail(nodeDefName);

    public float ResolvedDiameterCm => AnatomyRoutingMath.ResolveReservedMeasure(diameterCm, Def?.defaultDiameterCm ?? 0f);
    public float ResolvedSlack => AnatomyRoutingMath.ResolveReservedMeasure(slack, Def?.defaultSlack ?? 0f);

    public void EnsureGonadMeasures(int pawnThingId)
    {
        AnatomyNodeDef def = Def;
        if (def == null) return;
        bool usesDiameter = def.defaultDiameterCm > 0f;
        bool usesSlack = def.defaultSlack > 0f;
        if (!usesDiameter && !usesSlack) return;

        if (!sizeRolled)
        {
            int seed = AnatomyRoutingMath.StableGonadSeed(pawnThingId, parentLoadId, nodeDefName);
            if (usesDiameter)
            {
                diameterCm = nodeDefName == Comp_PawnAnatomy.NodeLeftOvary || nodeDefName == Comp_PawnAnatomy.NodeRightOvary
                    ? AnatomyRoutingMath.RollOvaryDiameterCm(seed)
                    : AnatomyRoutingMath.RollTestisDiameterCm(seed);
            }
            if (usesSlack)
                slack = AnatomyRoutingMath.RollScrotumSlack(seed);
            sizeRolled = true;
        }

        if (diameterCm <= 0f && usesDiameter)
            diameterCm = def.defaultDiameterCm;
        if (slack <= 0f && usesSlack)
            slack = def.defaultSlack;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref parentLoadId, "parentLoadId", -1);
        Scribe_Values.Look(ref nodeDefName, "nodeDefName");
        Scribe_Values.Look(ref intact, "intact", true);
        Scribe_Values.Look(ref vasectomized, "vasectomized", false);
        Scribe_Values.Look(ref diameterCm, "diameterCm", 0f);
        Scribe_Values.Look(ref slack, "slack", 0f);
        Scribe_Values.Look(ref sizeRolled, "sizeRolled", false);
    }
}

/// <summary>
/// 轻量解剖节点树组件（仅人形）：按实际存在的 RJW Penis / Vagina / Anus Hediff 的 loadID
/// 动态实例化与清理 XML AnatomyNodeDef；0 异性幽灵部位，双性单尿道统一指向唯一 BodyFluid_Bladder。
/// </summary>
public class Comp_PawnAnatomy : ThingComp
{
    public const string NodeVasDeferens = "BodyFluid_Node_VasDeferens";
    public const string NodeHymen = "BodyFluid_Node_Hymen";
    public const string NodeLeftTestis = "BodyFluid_Node_LeftTestis";
    public const string NodeRightTestis = "BodyFluid_Node_RightTestis";
    public const string NodeLeftOvary = "BodyFluid_Node_LeftOvary";
    public const string NodeRightOvary = "BodyFluid_Node_RightOvary";
    public const string NodeScrotum = "BodyFluid_Node_Scrotum";
    public const string NodeUrethraMale = "BodyFluid_Node_UrethraMale";
    public const string NodeUrethraFemale = "BodyFluid_Node_UrethraFemale";

    const float GlandCongestionAccumPerRare = 0.008f; // 约 5 天满 1.0（需持续锁贞操或强榨）
    const float GlandCongestionDecayPerRare = 0.004f; // 解锁后自然缓释

    private List<AnatomyNodeInstance> nodes = new List<AnatomyNodeInstance>();
    private float glandCongestionLevel;

    public Pawn Pawn => parent as Pawn;
    public IReadOnlyList<AnatomyNodeInstance> Nodes => nodes;
    public bool HasActiveNodes => nodes != null && nodes.Count > 0;
    public float GlandCongestionLevel => glandCongestionLevel;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref nodes, "BodyFluid.AnatomyNodes", LookMode.Deep);
        Scribe_Values.Look(ref glandCongestionLevel, "BodyFluid.GlandCongestionLevel", 0f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            nodes ??= new List<AnatomyNodeInstance>();
            if (Pawn != null && !Pawn.Dead && Pawn.RaceProps?.Humanlike == true)
                SyncFromRjwParts();
        }
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Pawn pawn = Pawn;
        if (pawn == null || pawn.Dead || pawn.Destroyed || !pawn.Spawned) return;
        if (pawn.RaceProps?.Humanlike != true || AdultSurgeryAge.TooYoung(pawn)) return;

        bool strained = IsUnderChastityOrForcedPump(pawn);
        if (strained)
        {
            float accum = GlandCongestionAccumPerRare * GetScrotumCongestionMult();
            glandCongestionLevel = UnityEngine.Mathf.Clamp01(glandCongestionLevel + accum);
        }
        else if (glandCongestionLevel > 0f)
        {
            glandCongestionLevel = UnityEngine.Mathf.Max(0f, glandCongestionLevel - GlandCongestionDecayPerRare);
        }

        SyncGlandCongestionHediff(pawn);
    }

    static bool IsUnderChastityOrForcedPump(Pawn pawn)
    {
        if (pawn?.apparel?.WornApparel == null) return false;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null)
        {
            if (nano.BreastPumpMode == NanoPumpMode.Strong || nano.GenitalPumpMode == NanoPumpMode.Strong)
                return true;
            if ((nano.GenitalsLocked && !nano.OpenGenitals) || (nano.AnusLocked && !nano.OpenAnus))
                return true;
        }
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            var bp = ap.TryGetComp<Comp_PortableBreastPump>();
            if (bp != null && bp.AutoPump && bp.ForcedMode) return true;
            var gp = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (gp != null && gp.AutoPump && gp.ForcedMode) return true;
            if (ap.def is bondage_gear_def bg && (bg.blocks_penis || bg.blocks_vagina))
                return true;
        }
        return false;
    }

    void SyncGlandCongestionHediff(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_GlandCongestion");
        if (def == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (glandCongestionLevel >= 0.15f)
        {
            if (existing == null)
            {
                existing = pawn.health.AddHediff(def);
            }
            if (existing != null)
                existing.Severity = UnityEngine.Mathf.Clamp(glandCongestionLevel, 0.15f, 1.0f);
        }
        else if (existing != null)
        {
            pawn.health.RemoveHediff(existing);
        }
    }

    /// <summary>清除腺体轻度郁结，并在原有郁结或强制舒缓时赋予短时舒缓增益（伴侣温和互动/乳胶温泉浸泡/医生理疗通用）。</summary>
    public bool RelieveGlandCongestion(bool grantReliefEvenIfMild = false)
    {
        Pawn pawn = Pawn;
        if (pawn?.health?.hediffSet == null || pawn.Dead) return false;
        HediffDef congDef = DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_GlandCongestion");
        Hediff cong = congDef != null ? pawn.health.hediffSet.GetFirstHediffOfDef(congDef) : null;
        bool hadCongestion = glandCongestionLevel >= 0.15f || cong != null;

        glandCongestionLevel = 0f;
        if (cong != null)
            pawn.health.RemoveHediff(cong);

        if (hadCongestion || grantReliefEvenIfMild)
        {
            HediffDef reliefDef = DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_GlandSoothingRelief");
            if (reliefDef != null)
            {
                Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(reliefDef);
                if (existing == null)
                    pawn.health.AddHediff(reliefDef);
                else
                    existing.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
            }
            ThoughtDef reliefThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_GlandSoothingThought");
            if (reliefThought != null)
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(reliefThought);
            return true;
        }
        return false;
    }

    static void ClearChamberIfPresent(Pawn pawn, BodyFluid.Fluids.FluidInfusionChamber chamber)
    {
        var comp = BodyFluid.Fluids.FluidInfusionUtility.TryGet(pawn, chamber);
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
            ClearChamberIfPresent(pawn, BodyFluid.Fluids.FluidInfusionChamber.Womb);
            ClearChamberIfPresent(pawn, BodyFluid.Fluids.FluidInfusionChamber.Anus);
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
            ClearChamberIfPresent(pawn, BodyFluid.Fluids.FluidInfusionChamber.Womb);
        if (!hasAnus)
            ClearChamberIfPresent(pawn, BodyFluid.Fluids.FluidInfusionChamber.Anus);

        if (activeParents.Count == 0)
        {
            nodes.Clear();
            return;
        }

        var activeLoadIds = new HashSet<int>();
        for (int p = 0; p < activeParents.Count; p++)
            activeLoadIds.Add(activeParents[p].loadId);

        Dictionary<string, (bool intact, bool vasectomized, float diameterCm, float slack, bool sizeRolled)> staleByDef = null;
        for (int i = 0; i < nodes.Count; i++)
        {
            var inst = nodes[i];
            if (inst == null || string.IsNullOrEmpty(inst.nodeDefName)) continue;
            if (!activeLoadIds.Contains(inst.parentLoadId))
            {
                staleByDef ??= new Dictionary<string, (bool, bool, float, float, bool)>();
                if (!staleByDef.ContainsKey(inst.nodeDefName))
                    staleByDef[inst.nodeDefName] = (inst.intact, inst.vasectomized, inst.diameterCm, inst.slack, inst.sizeRolled);
            }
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
                    bool initialIntact = def.defName == NodeHymen
                        ? (SexperienceCompat.TryGetHymenIntact(pawn) ?? true)
                        : true;
                    bool initialVas = false;
                    float initialDiameter = def.defaultDiameterCm;
                    float initialSlack = def.defaultSlack;
                    bool initialRolled = false;
                    if (staleByDef != null && staleByDef.TryGetValue(def.defName, out var prev))
                    {
                        initialIntact = prev.intact;
                        initialVas = prev.vasectomized;
                        if (prev.diameterCm > 0f) initialDiameter = prev.diameterCm;
                        if (prev.slack > 0f) initialSlack = prev.slack;
                        initialRolled = prev.sizeRolled || prev.diameterCm > 0f || prev.slack > 0f;
                    }
                    nodes.Add(new AnatomyNodeInstance
                    {
                        parentLoadId = ap.loadId,
                        nodeDefName = def.defName,
                        intact = initialIntact,
                        vasectomized = initialVas,
                        diameterCm = initialDiameter,
                        slack = initialSlack,
                        sizeRolled = initialRolled
                    });
                }
            }
        }

        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            var inst = nodes[i];
            if (inst == null || string.IsNullOrEmpty(inst.nodeDefName) || !wanted.Contains((inst.parentLoadId, inst.nodeDefName)))
                nodes.RemoveAt(i);
            else
                inst.EnsureGonadMeasures(pawn.thingIDNumber);
        }
        SyncHymenFromExternal();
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

    public void SyncHymenFromExternal()
    {
        if (nodes == null || Pawn == null) return;
        bool? extIntact = SexperienceCompat.TryGetHymenIntact(Pawn);
        if (!extIntact.HasValue) return;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n != null && n.nodeDefName == NodeHymen)
                n.intact = extIntact.Value;
        }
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

    public bool BreakHymen(int? parentLoadId = null, bool fromSex = true, bool syncExternal = true)
    {
        if (!HasActiveNodes && Pawn?.RaceProps?.Humanlike == true && !Pawn.Dead)
            SyncFromRjwParts();
        if (nodes == null) return false;

        bool changed = false;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n == null || n.nodeDefName != NodeHymen) continue;
            if (parentLoadId.HasValue && n.parentLoadId != parentLoadId.Value) continue;
            if (!n.intact) continue;
            n.intact = false;
            changed = true;
        }
        if (!changed) return false;

        if (syncExternal && Pawn != null)
        {
            bool handled = SexperienceCompat.TryBreakSexperienceHymen(Pawn, fromSex);
            if (!handled && Pawn.Spawned && !Pawn.Dead && Pawn.Map != null)
                FilthMaker.TryMakeFilth(Pawn.Position, Pawn.Map, ThingDefOf.Filth_Blood, Pawn.LabelShort, 1, FilthSourceFlags.Pawn);
        }
        return true;
    }

    public bool RepairHymen(int? parentLoadId = null, bool syncExternal = true)
    {
        if (!HasActiveNodes && Pawn?.RaceProps?.Humanlike == true && !Pawn.Dead)
            SyncFromRjwParts();
        if (nodes == null) return false;

        bool changed = false;
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n == null || n.nodeDefName != NodeHymen) continue;
            if (parentLoadId.HasValue && n.parentLoadId != parentLoadId.Value) continue;
            if (n.intact) continue;
            n.intact = true;
            changed = true;
        }
        if (!changed) return false;

        if (syncExternal && Pawn != null)
            SexperienceCompat.NotifyBodyFluidHymenRepaired(Pawn);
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

    public float GetTestisYieldMultiplier()
    {
        if (!TryGetPairedGonads(NodeLeftTestis, NodeRightTestis, out bool leftIntact, out float leftDiam, out bool rightIntact, out float rightDiam, out bool hasAny))
            return 1f;
        if (!hasAny) return 1f;
        return AnatomyRoutingMath.ComputeTestisYieldMultiplier(leftIntact, leftDiam, rightIntact, rightDiam);
    }

    public float GetTestisFertilityScale()
    {
        if (!TryGetPairedGonads(NodeLeftTestis, NodeRightTestis, out bool leftIntact, out float leftDiam, out bool rightIntact, out float rightDiam, out bool hasAny))
            return 1f;
        if (!hasAny) return 1f;
        return AnatomyRoutingMath.ComputeTestisFertilityScale(leftIntact, leftDiam, rightIntact, rightDiam);
    }

    public float GetOvaryFertilityScale()
    {
        if (!TryGetPairedGonads(NodeLeftOvary, NodeRightOvary, out bool leftIntact, out float leftDiam, out bool rightIntact, out float rightDiam, out bool hasAny))
            return 1f;
        if (!hasAny) return 1f;
        return AnatomyRoutingMath.ComputeOvaryFertilityScale(leftIntact, leftDiam, rightIntact, rightDiam);
    }

    /// <summary>有卵巢用卵巢，有睾丸再乘睾丸；双性两边都乘。无对应节点时为 1。</summary>
    public float GetGonadFertilityScale()
    {
        float scale = 1f;
        bool hasOvary = GetNode(NodeLeftOvary) != null || GetNode(NodeRightOvary) != null;
        bool hasTestis = GetNode(NodeLeftTestis) != null || GetNode(NodeRightTestis) != null;
        if (hasOvary) scale *= GetOvaryFertilityScale();
        if (hasTestis) scale *= GetTestisFertilityScale();
        return scale;
    }

    public float GetScrotumVolumeMl()
    {
        if (!TryGetPairedGonads(NodeLeftTestis, NodeRightTestis, out bool leftIntact, out float leftDiam, out bool rightIntact, out float rightDiam, out bool hasAny) || !hasAny)
            return 0f;
        AnatomyNodeInstance scrotum = GetNode(NodeScrotum);
        float slack = scrotum?.ResolvedSlack ?? AnatomyRoutingMath.DefaultScrotumSlack;
        return AnatomyRoutingMath.ComputeScrotumVolumeMl(leftIntact, leftDiam, rightIntact, rightDiam, slack);
    }

    public float GetScrotumCongestionMult()
    {
        AnatomyNodeInstance scrotum = GetNode(NodeScrotum);
        if (scrotum == null) return 1f;
        return AnatomyRoutingMath.ComputeScrotumCongestionMult(scrotum.ResolvedSlack);
    }

    public bool TryGetPairedGonads(
        string leftDef, string rightDef,
        out bool leftIntact, out float leftDiameterCm,
        out bool rightIntact, out float rightDiameterCm,
        out bool hasAny)
    {
        leftIntact = false;
        rightIntact = false;
        leftDiameterCm = 0f;
        rightDiameterCm = 0f;
        hasAny = false;
        if (nodes == null) return false;
        for (int i = 0; i < nodes.Count; i++)
        {
            AnatomyNodeInstance n = nodes[i];
            if (n == null) continue;
            if (n.nodeDefName == leftDef)
            {
                hasAny = true;
                leftIntact |= n.intact;
                if (n.intact) leftDiameterCm = n.ResolvedDiameterCm;
            }
            else if (n.nodeDefName == rightDef)
            {
                hasAny = true;
                rightIntact |= n.intact;
                if (n.intact) rightDiameterCm = n.ResolvedDiameterCm;
            }
        }
        return true;
    }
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

    public static float GetGonadFertilityScale(Pawn pawn)
    {
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        if (anatomy == null) return 1f;
        if (!anatomy.HasActiveNodes)
            anatomy.SyncFromRjwParts();
        return anatomy.GetGonadFertilityScale();
    }

    public static float GetOvaryFertilityScale(Pawn pawn)
    {
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        if (anatomy == null) return 1f;
        if (!anatomy.HasActiveNodes)
            anatomy.SyncFromRjwParts();
        return anatomy.GetOvaryFertilityScale();
    }

    public static void ClearTransientCaches()
    {
        Cache.Clear();
    }
}
