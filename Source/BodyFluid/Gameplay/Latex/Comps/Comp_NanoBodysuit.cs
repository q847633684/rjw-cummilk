using Verse;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.UI;
using RimWorld;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class CompProperties_NanoBodysuit : CompProperties
{
    public NanoPieceScope pieceScope = NanoPieceScope.Auto;
    public NanoPumpFlags pumps = NanoPumpFlags.All;
    public NanoPlugFlags plugs = NanoPlugFlags.All;
    public NanoInfusionFlags infusions = NanoInfusionFlags.All;
    public NanoOpeningFlags openings = NanoOpeningFlags.All;

    public CompProperties_NanoBodysuit()
    {
        compClass = typeof(Comp_NanoBodysuit);
    }

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string err in base.ConfigErrors(parentDef))
            yield return err;

        if (pieceScope == NanoPieceScope.Upper)
        {
            if ((pumps & (NanoPumpFlags.Cum | NanoPumpFlags.Vagina)) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Upper must not declare lower pumps ({pumps}).";
            if ((plugs & (NanoPlugFlags.Anus | NanoPlugFlags.Vagina)) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Upper must not declare lower plugs ({plugs}).";
            if ((openings & (NanoOpeningFlags.Genitals | NanoOpeningFlags.Urethra | NanoOpeningFlags.Anus)) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Upper must not declare lower openings ({openings}).";
            if ((infusions & (NanoInfusionFlags.Vagina | NanoInfusionFlags.Anus | NanoInfusionFlags.Bladder)) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Upper must not declare lower infusions ({infusions}).";
        }
        else if (pieceScope == NanoPieceScope.Lower)
        {
            if ((pumps & NanoPumpFlags.Breast) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Lower must not declare Breast pump.";
            if ((openings & (NanoOpeningFlags.Breasts | NanoOpeningFlags.Head)) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Lower must not declare Breasts/Head openings ({openings}).";
            if ((infusions & (NanoInfusionFlags.Breasts | NanoInfusionFlags.Mouth)) != 0)
                yield return $"[BodyFluid] {parentDef?.defName}: pieceScope=Lower must not declare Breasts/Mouth infusions ({infusions}).";
        }

        if (parentDef != null)
        {
            if ((pumps & NanoPumpFlags.Breast) != 0 && parentDef.GetCompProperties<CompProperties_PortableBreastPump>() == null)
                yield return $"[BodyFluid] {parentDef.defName}: declares pumps=Breast but lacks CompProperties_PortableBreastPump.";
            if ((pumps & NanoPumpFlags.Cum) != 0 && parentDef.GetCompProperties<CompProperties_PortableCumPump>() == null)
                yield return $"[BodyFluid] {parentDef.defName}: declares pumps=Cum but lacks CompProperties_PortableCumPump.";
            if ((pumps & NanoPumpFlags.Vagina) != 0 && parentDef.GetCompProperties<CompProperties_PortableVaginaPump>() == null)
                yield return $"[BodyFluid] {parentDef.defName}: declares pumps=Vagina but lacks CompProperties_PortableVaginaPump.";
        }
    }
}

public class Comp_NanoBodysuit : ThingComp
{
    NanoBodyForm bodyForm = NanoBodyForm.Suit;
    bool robeWorn;
    NanoHoodForm hoodForm = NanoHoodForm.None;
    NanoVisualStyle bodyStyle = NanoVisualStyle.Obsidian;
    NanoVisualStyle hoodStyle = NanoVisualStyle.Obsidian;
    bool hoodLocked;
    bool breastsLocked;
    bool genitalsLocked;
    bool anusLocked;
    bool urethraLocked;
    bool formLocked;
    bool openBreasts;
    bool openGenitals;
    bool openAnus;
    bool openUrethra;
    bool vaginalPlugWorn;
    bool catheterValveOpen;
    BodyFluid.Fluids.BagHangPosition catheterHangPos = BodyFluid.Fluids.BagHangPosition.None;
    Thing attachedSterileBag;
    bool hasBuiltInCatheter = true;
    NanoPumpMode breastPumpMode = NanoPumpMode.Basic;
    NanoPumpMode genitalPumpMode = NanoPumpMode.Basic;
    PumpIntensityTier lastBreastPumpTier = PumpIntensityTier.Basic;
    PumpIntensityTier lastGenitalPumpTier = PumpIntensityTier.Basic;
    NanoHoodForm hoodBeforeNeed = NanoHoodForm.None;
    int lastSwitchTick = -99999;
    int lastBodyNeedTick = -99999;
    int lastMouthNeedTick = -99999;
    bool addedPlug;
    bool bodyOpenedByAi;
    bool hoodOpenedByAi;
    bool aiOpenedBreasts;
    bool aiOpenedGenitals;
    bool aiOpenedAnus;
    // 肛塞是否佩戴：与后庭开口 openAnus 分开保存。
    bool plugWorn = true;

    CompProperties_NanoBodysuit Props => (CompProperties_NanoBodysuit)props;

    public Apparel Suit => parent as Apparel;
    public bool IsHololocked => Comp_LockableApparel.IsLockedApparel(Suit);

    public NanoBodyForm BodyForm => bodyForm;
    public bool RobeWorn => robeWorn;
    public NanoHoodForm HoodForm => hoodForm;
    public NanoVisualStyle BodyStyle => bodyStyle;
    public NanoVisualStyle HoodStyle => hoodStyle;
    public bool HoodLocked => IsHololocked && hoodLocked;
    public bool BreastsLocked => IsHololocked && breastsLocked;
    public bool GenitalsLocked => IsHololocked && genitalsLocked;
    public bool AnusLocked => IsHololocked && anusLocked;
    public bool UrethraLocked => IsHololocked && urethraLocked;
    public bool FormLocked => IsHololocked && formLocked;
    public bool AnyBodyPartLocked => BreastsLocked || GenitalsLocked || AnusLocked || UrethraLocked;
    public bool HasFormControls => IsFullBodyMorph || LatexApparelVisualCache.UsesRuntimeNanoStyle(Suit?.def);
    public bool OpenBreasts => openBreasts;
    public bool OpenGenitals => openGenitals;
    public bool OpenAnus => openAnus;
    public bool OpenUrethra => openUrethra;
    public bool VaginalPlugWorn => vaginalPlugWorn;
    public bool CatheterValveOpen => catheterValveOpen;
    public BodyFluid.Fluids.BagHangPosition CatheterHangPos => catheterHangPos;
    public Thing AttachedSterileBag => attachedSterileBag != null && !attachedSterileBag.Destroyed ? attachedSterileBag : null;
    public bool HasBuiltInCatheter => hasBuiltInCatheter;
    public bool IsCatheterControlLocked => UrethraLocked;

    public bool IsFullBodyMorph => PieceScope == NanoPieceScope.FullBody
        || (PieceScope == NanoPieceScope.Auto && NanoBodysuitUtility.IsFullBodyNanoApparel(Suit?.def));
    public bool HasRobeMorph => NanoSuitCoveragePolicy.HasBuiltInRobeMorph(Suit?.def);
    public bool HasHoodMorph => NanoSuitCoveragePolicy.HasBuiltInHoodMorph(Suit?.def);
    public bool IsBodyLayerActive => Suit?.def != null && (!IsFullBodyMorph || bodyForm != NanoBodyForm.None || robeWorn);
    public bool IsSealedSuit => IsFullBodyMorph && bodyForm == NanoBodyForm.Suit;

    public bool HasOpeningCapability(NanoOpeningFlags flag) => (Props.openings & flag) == flag;
    public bool HasPumpCapability(NanoPumpFlags flag) => (Props.pumps & flag) == flag;
    public bool HasPlugCapability(NanoPlugFlags flag) => (Props.plugs & flag) == flag;
    public bool HasInfusionCapability(NanoInfusionFlags flag) => (Props.infusions & flag) == flag;
    public NanoPieceScope PieceScope => Props.pieceScope;

    public bool SetVaginalPlugWorn(bool worn, bool byKeyholder = false)
    {
        if (vaginalPlugWorn == worn) return true;
        if (!byKeyholder && GenitalsLocked) return false;
        if (worn && openGenitals) return false;
        vaginalPlugWorn = worn;
        Pawn pawn = Suit?.Wearer;
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }
    public NanoPumpMode BreastPumpMode => breastPumpMode;
    public NanoPumpMode GenitalPumpMode => genitalPumpMode;
    public bool MouthCovered => hoodForm != NanoHoodForm.None;
    public bool AddedPlug => addedPlug;
    /// <summary>肛塞是否佩戴（独立于后庭开口）。</summary>
    public bool PlugWorn => plugWorn;
    public bool TransparentMode => bodyStyle == NanoVisualStyle.Transparent;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref bodyForm, "BodyFluid.NanoBodyForm", NanoBodyForm.Suit);
        Scribe_Values.Look(ref robeWorn, "BodyFluid.NanoRobeWorn", false);
        Scribe_Values.Look(ref hoodForm, "BodyFluid.NanoHoodForm", NanoHoodForm.None);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && bodyForm == NanoBodyForm.Robe)
        {
            bodyForm = NanoBodyForm.None;
            robeWorn = true;
        }
        NanoVisualStyle defaultStyle = LatexApparelVisualCache.DefaultNanoStyleFor(parent?.def);
        Scribe_Values.Look(ref bodyStyle, "BodyFluid.NanoBodyStyle", defaultStyle);
        Scribe_Values.Look(ref hoodStyle, "BodyFluid.NanoHoodStyle", defaultStyle);
        Scribe_Values.Look(ref hoodLocked, "BodyFluid.NanoHoodLocked", false);
        Scribe_Values.Look(ref breastsLocked, "BodyFluid.NanoBreastsLocked", false);
        Scribe_Values.Look(ref genitalsLocked, "BodyFluid.NanoGenitalsLocked", false);
        Scribe_Values.Look(ref anusLocked, "BodyFluid.NanoAnusLocked", false);
        Scribe_Values.Look(ref urethraLocked, "BodyFluid.NanoUrethraLocked", false);
        Scribe_Values.Look(ref formLocked, "BodyFluid.NanoFormLocked", false);
        Scribe_Values.Look(ref openBreasts, "BodyFluid.NanoOpenBreasts", false);
        Scribe_Values.Look(ref openGenitals, "BodyFluid.NanoOpenGenitals", false);
        Scribe_Values.Look(ref openAnus, "BodyFluid.NanoOpenAnus", false);
        Scribe_Values.Look(ref openUrethra, "BodyFluid.NanoOpenUrethra", false);
        Scribe_Values.Look(ref vaginalPlugWorn, "BodyFluid.NanoVaginalPlugWorn", false);
        Scribe_Values.Look(ref catheterValveOpen, "BodyFluid.NanoCatheterValveOpen", false);
        Scribe_Values.Look(ref catheterHangPos, "BodyFluid.NanoCatheterHangPos", BodyFluid.Fluids.BagHangPosition.None);
        Scribe_References.Look(ref attachedSterileBag, "BodyFluid.NanoAttachedSterileBag");
        Scribe_Values.Look(ref hasBuiltInCatheter, "BodyFluid.NanoHasBuiltInCatheter", true);
        Scribe_Values.Look(ref breastPumpMode, "BodyFluid.NanoBreastPumpMode", NanoPumpMode.Basic);
        Scribe_Values.Look(ref genitalPumpMode, "BodyFluid.NanoGenitalPumpMode", NanoPumpMode.Basic);
        Scribe_Values.Look(ref lastBreastPumpTier, "BodyFluid.NanoLastBreastTier", PumpIntensityTier.Basic);
        Scribe_Values.Look(ref lastGenitalPumpTier, "BodyFluid.NanoLastGenitalTier", PumpIntensityTier.Basic);
        Scribe_Values.Look(ref hoodBeforeNeed, "BodyFluid.NanoHoodBeforeNeed", NanoHoodForm.None);
        Scribe_Values.Look(ref lastSwitchTick, "BodyFluid.NanoLastSwitch", -99999);
        Scribe_Values.Look(ref lastBodyNeedTick, "BodyFluid.NanoLastBodyNeed", -99999);
        Scribe_Values.Look(ref lastMouthNeedTick, "BodyFluid.NanoLastMouthNeed", -99999);
        Scribe_Values.Look(ref addedPlug, "BodyFluid.NanoAddedPlug", false);
        Scribe_Values.Look(ref plugWorn, "BodyFluid.NanoPlugWorn", false, forceSave: true);
        Scribe_Values.Look(ref bodyOpenedByAi, "BodyFluid.NanoBodyAi", false);
        Scribe_Values.Look(ref hoodOpenedByAi, "BodyFluid.NanoHoodAi", false);
        Scribe_Values.Look(ref aiOpenedBreasts, "BodyFluid.NanoAiOpenBreasts", false);
        Scribe_Values.Look(ref aiOpenedGenitals, "BodyFluid.NanoAiOpenGenitals", false);
        Scribe_Values.Look(ref aiOpenedAnus, "BodyFluid.NanoAiOpenAnus", false);
    }

    public override void PostPostMake()
    {
        base.PostPostMake();
        ApplyDefaultVisualStyleFromDef();
    }

    public override void Notify_Equipped(Pawn pawn)
    {
        base.Notify_Equipped(pawn);
        ApplyPieceScopeDefaults();
        SyncEffects(pawn);
        Dirty(pawn);
    }

    void ApplyDefaultVisualStyleFromDef()
    {
        NanoVisualStyle style = LatexApparelVisualCache.DefaultNanoStyleFor(parent?.def);
        bodyStyle = style;
        hoodStyle = style;
    }

    void ApplyPieceScopeDefaults()
    {
        ThingDef def = Suit?.def;
        if (def == null) return;
        if (NanoBodysuitUtility.IsUpperPieceNano(def))
        {
            hasBuiltInCatheter = false;
            genitalPumpMode = NanoPumpMode.Off;
            addedPlug = false;
            plugWorn = false;
            bodyForm = NanoBodyForm.None;
            hoodForm = NanoHoodForm.None;
            genitalsLocked = anusLocked = urethraLocked = false;
            openGenitals = openAnus = openUrethra = false;
        }
        else if (NanoBodysuitUtility.IsLowerPieceNano(def))
        {
            breastPumpMode = NanoPumpMode.Off;
            breastsLocked = false;
            openBreasts = false;
            bodyForm = NanoBodyForm.None;
            hoodForm = NanoHoodForm.None;
        }
    }

    public override void Notify_Unequipped(Pawn pawn)
    {
        Thing bag = DetachSterileBag();
        if (bag != null && !bag.Destroyed && pawn != null)
            BodyFluid.Fluids.CatheterUtility.MoveBagToWearerInventory(pawn, bag, dropNearIfFull: true);
        ClearEffects(pawn);
        Dirty(pawn);
        base.Notify_Unequipped(pawn);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        Thing bag = DetachSterileBag();
        if (bag != null && !bag.Destroyed && bag.holdingOwner == null && !bag.Spawned
            && previousMap != null && parent != null && parent.PositionHeld.InBounds(previousMap))
        {
            GenPlace.TryPlaceThing(bag, parent.PositionHeld, previousMap, ThingPlaceMode.Near);
        }
        base.PostDestroy(mode, previousMap);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Pawn pawn = Suit?.Wearer;
        if (pawn == null || pawn.Dead) return;
        TickAi(pawn);
        SyncEffects(pawn);
        if (hasBuiltInCatheter)
        {
            BodyFluid.Fluids.CatheterFlowUtility.TickCatheter(pawn, 250);
            BodyFluid.Fluids.CatheterLinkUtility.TickLinkedPair(pawn, 250);
            BodyFluid.Fluids.CatheterLinkUtility.TickMutualLatexBagResonance(pawn, 250);
        }
        else if (BodyFluid.Fluids.CatheterUtility.GetWornCatheterComp(pawn) != null)
        {
            // 旧档可能同时穿着独立导尿管：由独立导尿管组件负责对连 tick，避免重复
        }
        else
        {
            BodyFluid.Fluids.CatheterFlowUtility.TickCatheter(pawn, 250);
            BodyFluid.Fluids.CatheterLinkUtility.TickMutualLatexBagResonance(pawn, 250);
        }
    }

    public override string CompInspectStringExtra()
    {
        string bodyStr = robeWorn
            ? $"{BodyLabel(bodyForm)}+{BodyLabel(NanoBodyForm.Robe)} · {StyleLabel(bodyStyle)}"
            : $"{BodyLabel(bodyForm)} · {StyleLabel(bodyStyle)}";
        string hoodStr = $"{HoodLabel(hoodForm)} · {StyleLabel(hoodStyle)}";
        string s = "BodyFluid.NanoSuitInspect".Translate(
            bodyStr,
            hoodStr,
            FormLocked ? "BodyFluid.NanoLocked".Translate() : "BodyFluid.NanoUnlocked".Translate(),
            HoodLocked ? "BodyFluid.NanoLocked".Translate() : "BodyFluid.NanoUnlocked".Translate());

        if (IsHololocked && (breastsLocked || genitalsLocked || anusLocked || urethraLocked || formLocked))
        {
            var lockList = new List<string>(5);
            if (breastsLocked) lockList.Add("BodyFluid.NanoBreastsLock".Translate());
            if (genitalsLocked) lockList.Add("BodyFluid.NanoGenitalsLock".Translate());
            if (anusLocked) lockList.Add("BodyFluid.NanoAnusLock".Translate());
            if (urethraLocked) lockList.Add("BodyFluid.NanoUrethraLock".Translate());
            if (formLocked) lockList.Add("BodyFluid.NanoFormLock".Translate());
            s += "\n" + string.Join(" · ", lockList);
        }

        if (openBreasts || openGenitals || openAnus || openUrethra)
        {
            var openList = new List<string>(4);
            if (openBreasts) openList.Add("BodyFluid.NanoSlitBreasts".Translate());
            if (openGenitals) openList.Add(DynamicGenitalOrificeLabel(Suit?.Wearer));
            if (openAnus) openList.Add("BodyFluid.NanoSlitAnus".Translate());
            if (openUrethra) openList.Add("BodyFluid.NanoSlitUrethra".Translate());
            s += "\n" + "BodyFluid.NanoOpeningsInspect".Translate(string.Join(", ", openList));
        }
        return s;
    }

    static string DynamicGenitalOrificeLabel(Pawn pawn)
    {
        bool hasVagina = false;
        bool hasPenis = false;
        if (pawn != null)
        {
            try
            {
                hasVagina = rjw.Genital_Helper.has_vagina(pawn);
                hasPenis = rjw.Genital_Helper.has_penis_fertile(pawn) || rjw.Genital_Helper.has_penis_infertile(pawn);
            }
            catch { }
        }
        if (hasVagina && hasPenis) return "BodyFluid.OrificeDualGenitals".Translate();
        if (hasVagina) return "BodyFluid.OrificeVagina".Translate();
        if (hasPenis) return "BodyFluid.OrificePenis".Translate();
        return "BodyFluid.NanoSlitGenitals".Translate();
    }

    public bool SetBodyForm(NanoBodyForm form, bool ai, bool byKeyholder = false, Pawn actor = null, bool allowDropExternal = true)
    {
        if (form == NanoBodyForm.Robe)
            return SetRobeWorn(true, ai, byKeyholder, actor, allowDropExternal);
        bool retract = form == NanoBodyForm.None;
        if (!PumpIntensityMath.CanChangeNanoBodyForm(retract, AnyBodyPartLocked, FormLocked, byKeyholder))
            return false;
        if (form == bodyForm && !(retract && robeWorn))
        {
            if (ai && bodyOpenedByAi)
                lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;
            if (!ai) Dirty(Suit?.Wearer);
            return true;
        }
        bool nextRobe = retract ? false : robeWorn;
        Pawn pawn = Suit?.Wearer;
        if (!TryClearConflictsForState(pawn, form, nextRobe, hoodForm, openBreasts, openGenitals, openAnus, openUrethra, actor, ai, allowDropExternal))
            return false;
        bodyForm = form;
        robeWorn = nextRobe;
        bodyOpenedByAi = ai && form != NanoBodyForm.Suit;
        if (bodyOpenedByAi)
            lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;
        MarkSwitched();
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }

    public bool SetRobeWorn(bool worn, bool ai = false, bool byKeyholder = false, Pawn actor = null, bool allowDropExternal = true)
    {
        if (!HasRobeMorph) return false;
        if (!byKeyholder && FormLocked) return false;
        if (robeWorn == worn) return true;
        Pawn pawn = Suit?.Wearer;
        if (worn && !TryClearConflictsForState(pawn, bodyForm, true, hoodForm, openBreasts, openGenitals, openAnus, openUrethra, actor, ai, allowDropExternal))
            return false;
        robeWorn = worn;
        if (ai && worn)
        {
            bodyOpenedByAi = true;
            lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;
        }
        MarkSwitched();
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }

    public bool SetHoodForm(NanoHoodForm form, bool ai, bool byKeyholder = false, Pawn actor = null, bool allowDropExternal = true)
    {
        if (form != NanoHoodForm.None && !HasHoodMorph) return false;
        if (!byKeyholder && HoodLocked) return false;
        Pawn pawn = Suit?.Wearer;
        if (form != NanoHoodForm.None
            && !TryClearConflictsForState(pawn, bodyForm, robeWorn, form, openBreasts, openGenitals, openAnus, openUrethra, actor, ai, allowDropExternal))
            return false;
        bool wasCovered = MouthCovered;
        bool willCover = form != NanoHoodForm.None;
        if (!ai)
        {
            hoodBeforeNeed = form;
            hoodOpenedByAi = false;
        }
        else if (wasCovered && !willCover)
        {
            hoodBeforeNeed = hoodForm;
            hoodOpenedByAi = true;
        }
        else if (willCover)
        {
            hoodOpenedByAi = false;
        }
        hoodForm = form;
        if (ai && hoodOpenedByAi)
            lastMouthNeedTick = Find.TickManager?.TicksGame ?? 0;
        MarkSwitched();
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }

    public bool SetBodyStyle(NanoVisualStyle style, bool byKeyholder = false)
    {
        if (style == bodyStyle) return true;
        if (!byKeyholder && FormLocked) return false;
        bodyStyle = style;
        Dirty(Suit?.Wearer);
        return true;
    }

    public bool SetHoodStyle(NanoVisualStyle style, bool byKeyholder = false)
    {
        if (style == hoodStyle) return true;
        if (!byKeyholder && HoodLocked) return false;
        hoodStyle = style;
        Dirty(Suit?.Wearer);
        return true;
    }

    public bool SetTransparentMode(bool transparent, bool byKeyholder = false)
    {
        NanoVisualStyle target = transparent ? NanoVisualStyle.Transparent : NanoVisualStyle.Obsidian;
        bool okBody = SetBodyStyle(target, byKeyholder);
        bool okHood = SetHoodStyle(target, byKeyholder);
        return okBody || okHood;
    }

    public bool SetOpening(bool? breasts = null, bool? genitals = null, bool? anus = null, bool ai = false, bool byKeyholder = false, bool? urethra = null, Pawn actor = null, bool allowDropExternal = true)
    {
        bool changed = false;

        if (breasts.HasValue && openBreasts != breasts.Value)
        {
            if (!byKeyholder && BreastsLocked)
            {
                if (ai) breasts = null;
                else return false;
            }
            else if (Suit?.Wearer != null)
            {
                BreastPoolExtensions.DiscoverBreasts(Suit.Wearer);
            }
        }
        if (genitals.HasValue && openGenitals != genitals.Value)
        {
            if (!byKeyholder && GenitalsLocked)
            {
                if (ai) genitals = null;
                else return false;
            }
            else if (Suit?.Wearer != null)
            {
                BodyFluid.RJW.RJWSexPartExtensions.DiscoverGenitals(Suit.Wearer);
            }
        }
        if (anus.HasValue && openAnus != anus.Value)
        {
            if (!byKeyholder && AnusLocked)
            {
                if (ai) anus = null;
                else return false;
            }
            else if (Suit?.Wearer != null)
            {
                BodyFluid.RJW.RJWSexPartExtensions.DiscoverAnus(Suit.Wearer);
            }
        }
        if (urethra.HasValue && openUrethra != urethra.Value)
        {
            if (!byKeyholder && UrethraLocked)
            {
                if (ai) urethra = null;
                else return false;
            }
        }

        // 12.7 / 13.8 #3：关口前先检查外部占用设备（已验权）；有带锁外部设备且无钥匙则拦截，未锁设备自动摘除，关口后泵回待机
        Pawn wearer = Suit?.Wearer;
        bool closingAny = (breasts == false && openBreasts)
            || (genitals == false && openGenitals)
            || (anus == false && openAnus)
            || (urethra == false && openUrethra);
        if (closingAny)
        {
            if (NanoSuitCoveragePolicy.IsDynamicMorphSuit(Suit?.def))
            {
                bool nextB = breasts ?? openBreasts;
                bool nextG = genitals ?? openGenitals;
                bool nextA = anus ?? openAnus;
                bool nextU = urethra ?? openUrethra;
                if (!TryClearConflictsForState(wearer, bodyForm, robeWorn, hoodForm, nextB, nextG, nextA, nextU, actor, ai, allowDropExternal))
                    return false;
            }
            else
            {
                if (breasts == false && openBreasts && !TryClearExternalOccupiersForClose(wearer, BodyFluid.Data.UnifiedBodyPort.Breasts, actor, ai, allowDropExternal))
                    return false;
                if (genitals == false && openGenitals && !TryClearExternalOccupiersForClose(wearer, BodyFluid.Data.UnifiedBodyPort.Genitals, actor, ai, allowDropExternal))
                    return false;
                if (anus == false && openAnus && !TryClearExternalOccupiersForClose(wearer, BodyFluid.Data.UnifiedBodyPort.Anus, actor, ai, allowDropExternal))
                    return false;
                if (urethra == false && openUrethra && !TryClearExternalOccupiersForClose(wearer, BodyFluid.Data.UnifiedBodyPort.Urethra, actor, ai, allowDropExternal))
                    return false;
            }
        }

        if (breasts.HasValue && openBreasts != breasts.Value)
        {
            openBreasts = breasts.Value;
            aiOpenedBreasts = ai && breasts.Value;
            breastPumpMode = NanoPumpMode.Off;
            changed = true;
        }
        if (genitals.HasValue && openGenitals != genitals.Value)
        {
            openGenitals = genitals.Value;
            aiOpenedGenitals = ai && genitals.Value;
            genitalPumpMode = NanoPumpMode.Off;
            changed = true;
        }
        if (anus.HasValue && openAnus != anus.Value)
        {
            openAnus = anus.Value;
            aiOpenedAnus = ai && anus.Value;
            // 打开开口时内置塞收起；关闭开口不自动戴回（戴回走肛塞按钮）
            if (openAnus && plugWorn)
                plugWorn = false;
            changed = true;
        }
        if (urethra.HasValue && openUrethra != urethra.Value)
        {
            openUrethra = urethra.Value;
            if (openUrethra)
            {
                catheterValveOpen = false;
                catheterHangPos = BodyFluid.Fluids.BagHangPosition.None;
            }
            changed = true;
        }
        if (ai && (aiOpenedBreasts || aiOpenedGenitals || aiOpenedAnus))
            lastBodyNeedTick = Find.TickManager?.TicksGame ?? 0;

        if (changed)
        {
            Pawn pawn = Suit?.Wearer;
            SyncEffects(pawn);
            Dirty(pawn);
        }
        return true;
    }

    public void CopyStateTo(Comp_NanoBodysuit dest)
    {
        if (dest == null) return;
        dest.bodyForm = bodyForm;
        dest.robeWorn = robeWorn;
        dest.hoodForm = hoodForm;
        dest.bodyStyle = bodyStyle;
        dest.hoodStyle = hoodStyle;
        dest.hoodLocked = hoodLocked;
        dest.breastsLocked = breastsLocked;
        dest.genitalsLocked = genitalsLocked;
        dest.anusLocked = anusLocked;
        dest.urethraLocked = urethraLocked;
        dest.formLocked = formLocked;
        dest.openBreasts = openBreasts;
        dest.openGenitals = openGenitals;
        dest.openAnus = openAnus;
        dest.openUrethra = openUrethra;
        dest.vaginalPlugWorn = vaginalPlugWorn;
        dest.catheterValveOpen = catheterValveOpen;
        dest.catheterHangPos = catheterHangPos;
        dest.attachedSterileBag = attachedSterileBag;
        dest.hasBuiltInCatheter = hasBuiltInCatheter;
        dest.breastPumpMode = breastPumpMode;
        dest.genitalPumpMode = genitalPumpMode;
        dest.lastBreastPumpTier = lastBreastPumpTier;
        dest.lastGenitalPumpTier = lastGenitalPumpTier;
        dest.hoodBeforeNeed = hoodBeforeNeed;
        dest.lastSwitchTick = lastSwitchTick;
        dest.lastBodyNeedTick = lastBodyNeedTick;
        dest.lastMouthNeedTick = lastMouthNeedTick;
        dest.addedPlug = addedPlug;
        dest.bodyOpenedByAi = bodyOpenedByAi;
        dest.hoodOpenedByAi = hoodOpenedByAi;
        dest.aiOpenedBreasts = aiOpenedBreasts;
        dest.aiOpenedGenitals = aiOpenedGenitals;
        dest.aiOpenedAnus = aiOpenedAnus;
        dest.plugWorn = plugWorn;
    }

    bool TryClearConflictsForState(
        Pawn wearer,
        NanoBodyForm targetForm,
        bool targetRobe,
        NanoHoodForm targetHood,
        bool openB,
        bool openG,
        bool openA,
        bool openU,
        Pawn actor,
        bool ai,
        bool allowDropExternal = true)
    {
        var worn = wearer?.apparel?.WornApparel;
        if (worn == null || worn.Count == 0 || Suit?.def == null) return true;
        if (!NanoSuitCoveragePolicy.IsDynamicMorphSuit(Suit.def)) return true;

        List<Apparel> toDrop = null;
        BodyDef body = wearer.RaceProps?.body;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def == null || ap == Suit) continue;
            if (!NanoSuitCoveragePolicy.ConflictsWithState(
                    Suit.def, targetForm, targetRobe, targetHood, openB, openG, openA, openU, ap.def, body, out _))
                continue;
            if (!allowDropExternal)
                return false;
            if (AccessGate.IsGearLocked(ap))
            {
                if (ai || actor == null)
                    return false;
                if (BodyFluid.Lactation.BodyPortResolver.IsBlockedBySiblingMutualLock(actor, wearer, isEmergency: false))
                    return false;
                if (!BodyFluid.RJW.RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap))
                    return false;
            }
            toDrop ??= new List<Apparel>(4);
            toDrop.Add(ap);
        }

        if (toDrop != null)
        {
            for (int i = 0; i < toDrop.Count; i++)
            {
                Apparel ap = toDrop[i];
                Patch_NanoSuitExclusiveGear_Wear.KeepLinkedSterileBagWithWearer(wearer, ap);
                wearer.apparel.Remove(ap);
                if (ap.Spawned) ap.DeSpawn();
                if (wearer.MapHeld != null)
                    GenPlace.TryPlaceThing(ap, wearer.PositionHeld, wearer.MapHeld, ThingPlaceMode.Near);
                else
                    wearer.inventory?.innerContainer?.TryAddOrTransfer(ap);
            }
        }
        return true;
    }

    bool TryClearExternalOccupiersForClose(Pawn wearer, BodyFluid.Data.UnifiedBodyPort port, Pawn actor, bool ai, bool allowDropExternal = true)
    {
        var worn = wearer?.apparel?.WornApparel;
        if (worn == null || worn.Count == 0) return true;
        List<Apparel> toDrop = null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap == Suit) continue;
            if (!ExternalApparelOccupiesPort(ap, port)) continue;
            if (!allowDropExternal)
                return false;
            if (AccessGate.IsGearLocked(ap))
            {
                if (ai || actor == null)
                    return false;
                if (BodyFluid.Lactation.BodyPortResolver.IsBlockedBySiblingMutualLock(actor, wearer, isEmergency: false))
                    return false;
                if (!BodyFluid.RJW.RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap))
                    return false;
            }
            toDrop ??= new List<Apparel>(2);
            toDrop.Add(ap);
        }
        if (toDrop != null)
        {
            for (int i = 0; i < toDrop.Count; i++)
            {
                Apparel ap = toDrop[i];
                Patch_NanoSuitExclusiveGear_Wear.KeepLinkedSterileBagWithWearer(wearer, ap);
                wearer.apparel.Remove(ap);
                if (ap.Spawned) ap.DeSpawn();
                if (wearer.MapHeld != null)
                    GenPlace.TryPlaceThing(ap, wearer.PositionHeld, wearer.MapHeld, ThingPlaceMode.Near);
                else
                    wearer.inventory?.innerContainer?.TryAddOrTransfer(ap);
            }
        }
        return true;
    }

    static bool ExternalApparelOccupiesPort(Apparel ap, BodyFluid.Data.UnifiedBodyPort port)
    {
        if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) return false;
        return port switch
        {
            BodyFluid.Data.UnifiedBodyPort.Breasts => ap.TryGetComp<Comp_PortableBreastPump>() != null
                || BodyFluidNippleJewelryHelper.IsBodyFluidNippleJewelry(ap.def)
                || BodyFluidNippleJewelryHelper.IsS16ConflictingNippleApparel(ap.def),
            BodyFluid.Data.UnifiedBodyPort.Genitals => Comp_PortableGenitalPumpBase.GetCompOn(ap, ap.Wearer) != null
                || ap.TryGetComp<Cumpilation.Leaking.Comp_SealCum>() != null,
            BodyFluid.Data.UnifiedBodyPort.Anus => ap.def is BodyFluid.Gear.anal_plug_def,
            BodyFluid.Data.UnifiedBodyPort.Urethra => ap.TryGetComp<BodyFluid.Fluids.Comp_Catheter>() != null,
            _ => false
        };
    }

    public static PumpIntensityTier ToIntensityTier(NanoPumpMode mode) => mode switch
    {
        NanoPumpMode.Gentle => PumpIntensityTier.Gentle,
        NanoPumpMode.Strong => PumpIntensityTier.Strong,
        _ => PumpIntensityTier.Basic
    };

    public static NanoPumpMode ToNanoMode(PumpIntensityTier tier) => tier switch
    {
        PumpIntensityTier.Gentle => NanoPumpMode.Gentle,
        PumpIntensityTier.Strong => NanoPumpMode.Strong,
        _ => NanoPumpMode.Basic
    };

    public bool SetBreastPumpEnabled(bool on, bool byKeyholder = false)
        => SetBreastPumpMode(on ? ToNanoMode(lastBreastPumpTier) : NanoPumpMode.Off, byKeyholder);

    public bool SetGenitalPumpEnabled(bool on, bool byKeyholder = false)
        => SetGenitalPumpMode(on ? ToNanoMode(lastGenitalPumpTier) : NanoPumpMode.Off, byKeyholder);

    public bool SetBreastPumpMode(NanoPumpMode mode, bool byKeyholder = false)
    {
        if (!byKeyholder && BreastsLocked) return false;
        if (mode != NanoPumpMode.Off && openBreasts) return false;
        if (mode != NanoPumpMode.Off)
            lastBreastPumpTier = ToIntensityTier(mode);
        if (breastPumpMode == mode) return true;
        breastPumpMode = mode;
        if (mode != NanoPumpMode.Off && Suit?.Wearer != null)
            BreastPoolExtensions.DiscoverBreasts(Suit.Wearer);
        SyncEffects(Suit?.Wearer);
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
        return true;
    }

    public bool SetGenitalPumpMode(NanoPumpMode mode, bool byKeyholder = false)
    {
        if (!byKeyholder && GenitalsLocked) return false;
        if (mode != NanoPumpMode.Off && openGenitals) return false;
        if (mode != NanoPumpMode.Off)
            lastGenitalPumpTier = ToIntensityTier(mode);
        if (genitalPumpMode == mode) return true;
        genitalPumpMode = mode;
        if (mode != NanoPumpMode.Off && Suit?.Wearer != null)
            BodyFluid.RJW.RJWSexPartExtensions.DiscoverGenitals(Suit.Wearer);
        SyncEffects(Suit?.Wearer);
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
        return true;
    }

    /// <summary>佩戴/撤去肛塞。只改肛塞，不动后庭开口。</summary>
    public bool SetPlugWorn(bool worn, bool byKeyholder = false)
    {
        if (!byKeyholder && AnusLocked) return false;
        if (plugWorn == worn) return true;
        plugWorn = worn;
        Pawn pawn = Suit?.Wearer;
        if (worn && pawn != null)
            BodyFluid.RJW.RJWSexPartExtensions.DiscoverAnus(pawn);
        SyncEffects(pawn);
        Dirty(pawn);
        return true;
    }

    public void SetHoodLocked(bool locked)
    {
        if (locked && !IsHololocked) return;
        if (hoodLocked == locked) return;
        hoodLocked = locked;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }
    public void SetBreastsLocked(bool locked)
    {
        if (locked && !IsHololocked) return;
        if (breastsLocked == locked) return;
        breastsLocked = locked;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }
    public void SetGenitalsLocked(bool locked)
    {
        if (locked && !IsHololocked) return;
        if (genitalsLocked == locked) return;
        genitalsLocked = locked;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }
    public void SetAnusLocked(bool locked)
    {
        if (locked && !IsHololocked) return;
        if (anusLocked == locked) return;
        anusLocked = locked;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public void SetUrethraLocked(bool locked)
    {
        if (locked && !IsHololocked) return;
        if (urethraLocked == locked) return;
        urethraLocked = locked;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public void SetFormLocked(bool locked)
    {
        if (locked && !IsHololocked) return;
        if (formLocked == locked) return;
        formLocked = locked;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public void LockAllSupportedParts()
    {
        if (!IsHololocked) return;
        if (HasOpeningCapability(NanoOpeningFlags.Breasts)) breastsLocked = true;
        if (HasOpeningCapability(NanoOpeningFlags.Genitals)) genitalsLocked = true;
        if (HasOpeningCapability(NanoOpeningFlags.Anus)) anusLocked = true;
        if (HasOpeningCapability(NanoOpeningFlags.Urethra)) urethraLocked = true;
        if (HasOpeningCapability(NanoOpeningFlags.Head)) hoodLocked = true;
        if (HasFormControls) formLocked = true;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public void UnlockAllParts()
    {
        hoodLocked = false;
        breastsLocked = false;
        genitalsLocked = false;
        anusLocked = false;
        urethraLocked = false;
        formLocked = false;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public void SetCatheterValveOpen(bool open, bool byKeyholder = false)
    {
        if (!byKeyholder && IsCatheterControlLocked) return;
        if (catheterValveOpen == open) return;
        catheterValveOpen = open;
        if (!open && Suit?.Wearer != null)
            BodyFluid.Fluids.CatheterLinkUtility.SetAutoLinkPaused(Suit.Wearer, true);
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public void SetCatheterHangPos(BodyFluid.Fluids.BagHangPosition hang, bool byKeyholder = false)
    {
        if (!byKeyholder && IsCatheterControlLocked) return;
        if (catheterHangPos == hang) return;
        catheterHangPos = hang;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
    }

    public bool AttachSterileBag(Thing bag)
    {
        if (attachedSterileBag != null && attachedSterileBag.Destroyed)
            attachedSterileBag = null;
        if (bag == null || bag.Destroyed || AttachedSterileBag != null) return false;
        if (bag.TryGetComp<BodyFluid.Fluids.Comp_SterileBag>() == null) return false;
        Pawn wearer = Suit?.Wearer;
        if (wearer != null)
            BodyFluid.Fluids.CatheterUtility.MoveBagToWearerInventory(wearer, bag);
        else if (bag.Spawned)
            bag.DeSpawn();
        attachedSterileBag = bag;
        bag.TryGetComp<BodyFluid.Fluids.Comp_SterileBag>()?.ApplyDrawColor();
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(wearer);
        return true;
    }

    public Thing DetachSterileBag()
    {
        Thing bag = attachedSterileBag;
        attachedSterileBag = null;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(Suit?.Wearer);
        return bag != null && !bag.Destroyed ? bag : null;
    }

    void MarkSwitched()
    {
        lastSwitchTick = Find.TickManager?.TicksGame ?? 0;
    }

    void TickAi(Pawn pawn)
    {
        bool mouthNeed = NanoBodysuitUtility.IsMouthNeedActive(pawn);
        bool bodyNeed = NanoBodysuitUtility.IsBodyNeedActive(pawn);
        int now = Find.TickManager.TicksGame;

        if (mouthNeed)
            lastMouthNeedTick = now;
        else if (hoodOpenedByAi && !HoodLocked
            && now - lastMouthNeedTick >= NanoBodysuitUtility.SwitchCooldownTicks)
        {
            if (SetHoodForm(hoodBeforeNeed, ai: true, allowDropExternal: false))
                hoodOpenedByAi = false;
        }

        if (bodyNeed)
            lastBodyNeedTick = now;
        else if (now - lastBodyNeedTick >= NanoBodysuitUtility.SwitchCooldownTicks)
        {
            if (bodyOpenedByAi && !FormLocked && !AnyBodyPartLocked)
            {
                bool restored = true;
                if (bodyForm != NanoBodyForm.Suit)
                    restored = SetBodyForm(NanoBodyForm.Suit, ai: true, allowDropExternal: false);
                if (robeWorn)
                    restored = SetRobeWorn(false, ai: true, allowDropExternal: false) && restored;
                if (restored)
                    bodyOpenedByAi = false;
            }
            if (aiOpenedBreasts || aiOpenedGenitals || aiOpenedAnus)
            {
                bool closed = SetOpening(
                    breasts: aiOpenedBreasts && !BreastsLocked ? false : (bool?)null,
                    genitals: aiOpenedGenitals && !GenitalsLocked ? false : (bool?)null,
                    anus: aiOpenedAnus && !AnusLocked ? false : (bool?)null,
                    ai: true,
                    allowDropExternal: false);
                if (closed)
                {
                    if (!BreastsLocked) aiOpenedBreasts = false;
                    if (!GenitalsLocked) aiOpenedGenitals = false;
                    if (!AnusLocked) aiOpenedAnus = false;
                }
            }
        }
    }

    void SyncEffects(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        bool isWorn = Suit?.Wearer == pawn;
        bool pumpsActive = isWorn && (!IsFullBodyMorph || bodyForm == NanoBodyForm.Suit);
        bool wrapped = isWorn && IsSealedSuit;
        bool keepWrapped = wrapped || HasOtherWornNanoState(pawn, checkWrapped: true);
        bool keepMouth = (isWorn && MouthCovered) || HasOtherWornNanoState(pawn, checkMouth: true);
        SetHediff(pawn, BodyFluidDefOf.BodyFluid_NanoSuitWrapped, keepWrapped);
        SetHediff(pawn, BodyFluidDefOf.BodyFluid_NanoHoodMouth, keepMouth);
        SyncPlug(pawn, pumpsActive && HasPlugCapability(NanoPlugFlags.Anus) && plugWorn);
        SyncPumps(pumpsActive);
    }

    void ClearEffects(Pawn pawn)
    {
        SyncPumps(false);
        if (pawn?.health?.hediffSet == null) return;
        if (!HasOtherWornNanoState(pawn, checkWrapped: true))
            SetHediff(pawn, BodyFluidDefOf.BodyFluid_NanoSuitWrapped, false);
        if (!HasOtherWornNanoState(pawn, checkMouth: true))
            SetHediff(pawn, BodyFluidDefOf.BodyFluid_NanoHoodMouth, false);
        SyncPlug(pawn, false);
    }

    bool HasOtherWornNanoState(Pawn pawn, bool checkWrapped = false, bool checkMouth = false)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap == Suit) continue;
            Comp_NanoBodysuit other = ap.TryGetComp<Comp_NanoBodysuit>();
            if (other == null) continue;
            if (checkWrapped && other.IsSealedSuit) return true;
            if (checkMouth && other.MouthCovered) return true;
        }
        return false;
    }

    void SyncPumps(bool bodyActive)
    {
        bool runBreast = bodyActive && HasPumpCapability(NanoPumpFlags.Breast) && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: true);
        Comp_PortableBreastPump breast = parent.TryGetComp<Comp_PortableBreastPump>();
        if (breast != null)
        {
            breast.SetAutoPump(runBreast);
            breast.SetIntensityTier(ToIntensityTier(breastPumpMode));
        }

        bool runGenital = bodyActive && NanoBodysuitUtility.NanoPumpShouldRun(Suit, breast: false);
        bool runCum = runGenital && HasPumpCapability(NanoPumpFlags.Cum);
        Comp_PortableCumPump cum = parent.TryGetComp<Comp_PortableCumPump>();
        if (cum != null)
        {
            cum.SetAutoPump(runCum);
            cum.SetIntensityTier(ToIntensityTier(genitalPumpMode));
        }

        bool runVag = runGenital && HasPumpCapability(NanoPumpFlags.Vagina);
        Comp_PortableVaginaPump vag = parent.TryGetComp<Comp_PortableVaginaPump>();
        if (vag != null)
        {
            vag.SetAutoPump(runVag);
            vag.SetIntensityTier(ToIntensityTier(genitalPumpMode));
        }
    }

    void SyncPlug(Pawn pawn, bool shouldPlug)
    {
        HediffDef plugged = NanoBodysuitUtility.PluggedDef;
        if (plugged == null || pawn?.health?.hediffSet == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(plugged);
        if (shouldPlug)
        {
            if (existing == null)
            {
                pawn.health.AddHediff(plugged);
                addedPlug = true;
            }
        }
        else if (addedPlug && existing != null)
        {
            pawn.health.RemoveHediff(existing);
            addedPlug = false;
        }
    }

    static void SetHediff(Pawn pawn, HediffDef def, bool on)
        => LatexCommonUtil.SetHediff(pawn, def, on);

    static void Dirty(Pawn pawn)
    {
        pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged(pawn);
    }

    public static string BodyLabel(NanoBodyForm form) => form switch
    {
        NanoBodyForm.None => "BodyFluid.NanoBodyNone".Translate(),
        NanoBodyForm.Robe => "BodyFluid.NanoBodyRobe".Translate(),
        NanoBodyForm.Harness => "BodyFluid.NanoBodyHarness".Translate(),
        _ => "BodyFluid.NanoBodySuit".Translate()
    };

    public static string HoodLabel(NanoHoodForm form) => form switch
    {
        NanoHoodForm.Hood => "BodyFluid.NanoHoodPlain".Translate(),
        NanoHoodForm.Cat => "BodyFluid.NanoHoodCat".Translate(),
        NanoHoodForm.Glory => "BodyFluid.NanoHoodGlory".Translate(),
        _ => "BodyFluid.NanoHoodNone".Translate()
    };

    public static string StyleLabel(NanoVisualStyle style) => style switch
    {
        NanoVisualStyle.Base => "BodyFluid.NanoStyleBase".Translate(),
        NanoVisualStyle.Transparent => "BodyFluid.NanoStyleTransparent".Translate(),
        NanoVisualStyle.Invisible => "BodyFluid.NanoStyleInvisible".Translate(),
        _ => "BodyFluid.NanoStyleObsidian".Translate()
    };

    public static string PumpModeLabel(NanoPumpMode mode) => mode switch
    {
        NanoPumpMode.Off => "BodyFluid.NanoStateOff".Translate(),
        NanoPumpMode.Gentle => "BodyFluid.NhtPumpModeGentle".Translate(),
        NanoPumpMode.Strong => "BodyFluid.NanoPumpStrong".Translate(),
        _ => "BodyFluid.NanoPumpBasic".Translate()
    };

    public static string PumpTierLabel(PumpIntensityTier tier) => tier switch
    {
        PumpIntensityTier.Gentle => "BodyFluid.NhtPumpModeGentle".Translate(),
        PumpIntensityTier.Strong => "BodyFluid.NanoPumpStrong".Translate(),
        _ => "BodyFluid.NanoPumpBasic".Translate()
    };
}
