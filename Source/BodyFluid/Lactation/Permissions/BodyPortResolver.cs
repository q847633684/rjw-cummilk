using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using RimWorld.Planet;
using rjw;
using BodyFluid.Gear;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Lactation;

/// <summary>
/// 三模块权限层 · 模块一：纯只读物理事实层（零副作用）。
/// 聚合覆盖端口的全部衣物（外层 + 多件中层纳米/活性衣 + 内层便携泵/导尿管/塞子/口球），
/// 严格遵循「全开才通畅、任一锁住即上锁」，并直供外部兼容桥与唯一持钥扫描口。
/// </summary>
public static class BodyPortResolver
{
    static readonly UnifiedBodyPort[] SinglePortOrder =
    {
        UnifiedBodyPort.LeftBreast,
        UnifiedBodyPort.RightBreast,
        UnifiedBodyPort.Penis,
        UnifiedBodyPort.Vagina,
        UnifiedBodyPort.Urethra,
        UnifiedBodyPort.Anus,
        UnifiedBodyPort.Head
    };

    public static void ExpandSinglePorts(UnifiedBodyPort mask, List<UnifiedBodyPort> output)
    {
        output.Clear();
        for (int i = 0; i < SinglePortOrder.Length; i++)
        {
            UnifiedBodyPort p = SinglePortOrder[i];
            if ((mask & p) != 0)
                output.Add(p);
        }
    }

    public static UnifiedBodyPort ResolvePortFromBodyPart(BodyPartRecord part)
    {
        if (part?.def == null) return UnifiedBodyPort.None;
        string name = part.def.defName;
        if (name == "BodyFluid_LeftBreast" || name == "BodyFluid_LeftNipple") return UnifiedBodyPort.LeftBreast;
        if (name == "BodyFluid_RightBreast" || name == "BodyFluid_RightNipple") return UnifiedBodyPort.RightBreast;
        if (name == "Chest") return UnifiedBodyPort.Breasts;
        if (name == "BodyFluid_Bladder" || name == "Bladder") return UnifiedBodyPort.Urethra;
        if (name == "BodyFluid_Rectum" || name == "Anus") return UnifiedBodyPort.Anus;
        if (name == "Genitals") return UnifiedBodyPort.Genitals;
        if (name == "Head" || name == "Jaw" || name == "Mouth") return UnifiedBodyPort.Head;
        return UnifiedBodyPort.None;
    }

    public static bool IsWearingArmbinder(Pawn pawn)
    {
        if (pawn == null) return false;
        return RjwBondageHelper.WearingArmbinder(pawn);
    }

    public static bool IsMouthBlocked(Pawn pawn, out string failKey)
    {
        failKey = null;
        if (pawn == null) return false;
        PortLockFacts facts = GetPortFacts(pawn, UnifiedBodyPort.Head, actor: null);
        if (!facts.IsOpen || facts.HasAnyPartOrInnerLock)
        {
            failKey = facts.FailReasonKey ?? AccessPolicyCore.FailMouthBlocked;
            return true;
        }
        return false;
    }

    public static bool IsPortBlocked(Pawn target, UnifiedBodyPort port, bool blockWhenMissing = false)
    {
        if (target == null || port == UnifiedBodyPort.None) return false;
        bool anyActive = false;
        for (int i = 0; i < SinglePortOrder.Length; i++)
        {
            UnifiedBodyPort single = SinglePortOrder[i];
            if ((port & single) == 0) continue;
            PortLockFacts f = GetPortFacts(target, single, actor: null);
            if (!f.IsActive) continue;
            anyActive = true;
            if (f.IsOpen && !f.HasInnerLock)
                return false;
        }
        return anyActive || blockWhenMissing;
    }

    public static PortLockFacts GetPortFacts(Pawn target, UnifiedBodyPort singlePort, Pawn actor = null, bool physicalKeysOnly = false)
    {
        if (target == null)
            return new PortLockFacts(singlePort, false, true, false, false, false, false, true, true, false, false);

        bool isActive = IsPortPhysicallyPresent(target, singlePort);
        bool allOpen = true;
        bool hasMasterLock = false;
        bool hasPartLock = false;
        bool hasInnerLock = false;
        string failKey = null;

        bool actorHasAllKeys = true;
        bool actorHasPhysicalKeys = true;
        bool checkedWornCatheter = false;

        var worn = target.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap?.def == null) continue;

                Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
                if (nano != null)
                {
                    EvaluateNanoLayer(nano, singlePort, ref allOpen, ref hasPartLock, ref hasInnerLock, ref failKey);
                    if (NanoCoversPort(nano, singlePort) && nano.IsHololocked)
                    {
                        hasMasterLock = true;
                        CheckKeyForGear(actor, ap, ref actorHasAllKeys, ref actorHasPhysicalKeys);
                    }
                    continue;
                }

                if (!GearCoversPort(ap, singlePort)) continue;

                bool gearLocked = IsGearLocked(ap);
                bool blocks = DoesGearPhysicallyBlockPort(ap, singlePort, gearLocked);
                if (blocks)
                {
                    allOpen = false;
                    if (IsInnerDevice(ap, singlePort))
                        hasInnerLock |= gearLocked;
                    else
                        hasPartLock |= gearLocked;
                    failKey ??= DefaultFailKey(singlePort);
                }
                else if (gearLocked)
                {
                    if (IsInnerDevice(ap, singlePort))
                        hasInnerLock = true;
                    else
                        hasPartLock = true;
                    failKey ??= DefaultFailKey(singlePort);
                }

                if (gearLocked)
                {
                    CheckKeyForGear(actor, ap, ref actorHasAllKeys, ref actorHasPhysicalKeys);
                    if (singlePort == UnifiedBodyPort.Urethra && ap.TryGetComp<Comp_Catheter>() != null)
                        checkedWornCatheter = true;
                }
            }
        }

        if (singlePort == UnifiedBodyPort.Urethra)
        {
            if (CatheterUtility.TryGetActiveCatheter(target, out _, out bool cathLocked, out _, out _))
            {
                if (cathLocked)
                {
                    hasInnerLock = true;
                    allOpen = false;
                    failKey ??= AccessPolicyCore.FailUrethraLocked;
                    if (!checkedWornCatheter)
                    {
                        Comp_Catheter cath = CatheterUtility.GetWornCatheterComp(target);
                        if (cath?.Apparel != null)
                            CheckKeyForGear(actor, cath.Apparel, ref actorHasAllKeys, ref actorHasPhysicalKeys);
                    }
                }
            }
        }

        if (actor == null)
        {
            actorHasAllKeys = false;
            actorHasPhysicalKeys = false;
        }
        else if (physicalKeysOnly)
        {
            actorHasAllKeys = actorHasPhysicalKeys;
        }

        bool isAssimilated100 = IsPortFullyAssimilated(target, singlePort);
        bool canRemote = actor != null && actor != target && IsActorRemoteCapable(actor, target, singlePort);
        bool mutualBlocked = actor != null && IsBlockedBySiblingMutualLock(actor, target, isEmergency: false);

        return new PortLockFacts(
            singlePort,
            isActive,
            allOpen,
            hasMasterLock,
            hasPartLock,
            hasInnerLock,
            isAssimilated100,
            actorHasAllKeys,
            actorHasPhysicalKeys,
            canRemote,
            mutualBlocked,
            failKey ?? DefaultFailKey(singlePort));
    }

    public static bool HoldsAllRequiredKeys(Pawn actor, Pawn target, UnifiedBodyPort port, bool physicalOnly = false)
    {
        if (actor == null || target == null) return false;
        for (int i = 0; i < SinglePortOrder.Length; i++)
        {
            UnifiedBodyPort single = SinglePortOrder[i];
            if ((port & single) == 0) continue;
            PortLockFacts f = GetPortFacts(target, single, actor, physicalOnly);
            if (!f.HasAnyLock) continue;
            if (physicalOnly ? !f.ActorHoldsPhysicalKeys : !f.ActorHoldsAllKeys)
                return false;
        }
        return true;
    }

    /// <summary>同胞契约互锁判定：伴侣离图/远行/倒地/被俘/死亡或危急场景自动豁免。</summary>
    public static bool IsBlockedBySiblingMutualLock(Pawn actor, Pawn target, bool isEmergency)
    {
        if (actor == null || target == null || isEmergency) return false;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(target, out Pawn partner) || partner == null)
            return false;
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null || !gc.TryGet(target, partner, out GameComponent_SiblingBond.PairRecord rec))
            return false;
        if (!rec.twinMutualLock && SiblingBondState.GetStage(target, partner) < SiblingBondStage.Contracted)
            return false;
        if (actor == partner) return false;
        if (IsSiblingPartnerUnavailableForMutualLock(target, partner))
            return false;
        if (SiblingExclusivityHelper.IsEmergencyBypass(target, SiblingExclusivityHelper.BlockContext.Medical))
            return false;
        return true;
    }

    static bool IsSiblingPartnerUnavailableForMutualLock(Pawn target, Pawn partner)
    {
        if (partner == null || partner.Dead || partner.Destroyed) return true;
        if (partner.Downed) return true;
        if (partner.IsPrisoner || partner.IsPrisonerOfColony) return true;
        if (partner.IsCaravanMember()) return true;
        if (!partner.Spawned || target.MapHeld == null || partner.MapHeld != target.MapHeld) return true;
        return false;
    }

    public static bool IsPortPhysicallyPresent(Pawn target, UnifiedBodyPort port)
    {
        if (target?.health?.hediffSet == null) return false;
        return port switch
        {
            UnifiedBodyPort.LeftBreast => target.GetBreastSidePart(isLeft: true) != null || target.HasRealBreastLeafParts() == false,
            UnifiedBodyPort.RightBreast => target.GetBreastSidePart(isLeft: false) != null || target.HasRealBreastLeafParts() == false,
            UnifiedBodyPort.Breasts => IsPortPhysicallyPresent(target, UnifiedBodyPort.LeftBreast) || IsPortPhysicallyPresent(target, UnifiedBodyPort.RightBreast),
            UnifiedBodyPort.Penis => Genital_Helper.has_penis_fertile(target) || Genital_Helper.has_penis_infertile(target),
            UnifiedBodyPort.Vagina => Genital_Helper.has_vagina(target),
            UnifiedBodyPort.Genitals => IsPortPhysicallyPresent(target, UnifiedBodyPort.Penis) || IsPortPhysicallyPresent(target, UnifiedBodyPort.Vagina),
            UnifiedBodyPort.Urethra => target.HasBodyPartDefInRace(BodyFluid.Fluids.RjwBodyPartLookup.Bladder)
                ? HasIntactBodyPart(target, BodyFluid.Fluids.RjwBodyPartLookup.Bladder)
                : (target.HasBodyPartDefInRace(BodyFluid.Fluids.RjwBodyPartLookup.Pelvis)
                    ? HasIntactBodyPart(target, BodyFluid.Fluids.RjwBodyPartLookup.Pelvis)
                    : true),
            UnifiedBodyPort.Anus => target.HasBodyPartDefInRace(BodyFluid.Fluids.RjwBodyPartLookup.Rectum)
                ? HasIntactBodyPart(target, BodyFluid.Fluids.RjwBodyPartLookup.Rectum)
                : (target.HasBodyPartDefInRace(BodyFluid.Fluids.RjwBodyPartLookup.Anus)
                    ? HasIntactBodyPart(target, BodyFluid.Fluids.RjwBodyPartLookup.Anus)
                    : true),
            UnifiedBodyPort.Head => true,
            _ => true
        };
    }

    static bool HasIntactBodyPart(Pawn target, BodyPartDef def)
    {
        if (def == null || target?.health?.hediffSet == null) return false;
        foreach (var p in target.health.hediffSet.GetNotMissingParts())
        {
            if (p?.def == def) return true;
        }
        return false;
    }

    static bool NanoCoversPort(Comp_NanoBodysuit nano, UnifiedBodyPort port)
    {
        return port switch
        {
            UnifiedBodyPort.LeftBreast or UnifiedBodyPort.RightBreast => nano.HasOpeningCapability(NanoOpeningFlags.Breasts),
            UnifiedBodyPort.Penis or UnifiedBodyPort.Vagina => nano.HasOpeningCapability(NanoOpeningFlags.Genitals),
            UnifiedBodyPort.Urethra => nano.HasOpeningCapability(NanoOpeningFlags.Urethra),
            UnifiedBodyPort.Anus => nano.HasOpeningCapability(NanoOpeningFlags.Anus),
            UnifiedBodyPort.Head => nano.HasOpeningCapability(NanoOpeningFlags.Head),
            _ => false
        };
    }

    static void EvaluateNanoLayer(
        Comp_NanoBodysuit nano,
        UnifiedBodyPort port,
        ref bool allOpen,
        ref bool hasPartLock,
        ref bool hasInnerLock,
        ref string failKey)
    {
        if (nano.IsFullBodyMorph && nano.BodyForm == NanoBodyForm.None && port != UnifiedBodyPort.Head)
            return;

        switch (port)
        {
            case UnifiedBodyPort.LeftBreast:
            case UnifiedBodyPort.RightBreast:
                if (!nano.HasOpeningCapability(NanoOpeningFlags.Breasts)) return;
                if (!nano.OpenBreasts) allOpen = false;
                if (nano.BreastsLocked) { hasPartLock = true; failKey ??= AccessPolicyCore.FailBreastLocked; }
                break;

            case UnifiedBodyPort.Penis:
            case UnifiedBodyPort.Vagina:
                if (!nano.HasOpeningCapability(NanoOpeningFlags.Genitals)) return;
                if (!nano.OpenGenitals) allOpen = false;
                if (nano.GenitalsLocked) { hasPartLock = true; failKey ??= AccessPolicyCore.FailGenitalLocked; }
                if (port == UnifiedBodyPort.Vagina && nano.VaginalPlugWorn)
                {
                    allOpen = false;
                    if (nano.GenitalsLocked) hasInnerLock = true;
                }
                break;

            case UnifiedBodyPort.Urethra:
                if (!nano.HasOpeningCapability(NanoOpeningFlags.Urethra)) return;
                if (!nano.OpenUrethra) allOpen = false;
                if (nano.UrethraLocked) { hasPartLock = true; failKey ??= AccessPolicyCore.FailUrethraLocked; }
                break;

            case UnifiedBodyPort.Anus:
                if (!nano.HasOpeningCapability(NanoOpeningFlags.Anus)) return;
                if (!nano.OpenAnus || nano.PlugWorn) allOpen = false;
                if (nano.AnusLocked) { hasPartLock = true; failKey ??= AccessPolicyCore.FailAnusBlocked; }
                break;

            case UnifiedBodyPort.Head:
                if (!nano.HasOpeningCapability(NanoOpeningFlags.Head)) return;
                if (nano.MouthCovered && !nano.OpenMouth) allOpen = false;
                if (nano.HoodLocked) { hasPartLock = true; failKey ??= AccessPolicyCore.FailMouthBlocked; }
                break;
        }
    }

    static bool GearCoversPort(Apparel ap, UnifiedBodyPort port)
    {
        var lp = ap.TryGetComp<Comp_LockableApparel>()?.LockProps;
        bondage_gear_def bg = ap.def as bondage_gear_def;

        switch (port)
        {
            case UnifiedBodyPort.LeftBreast:
            case UnifiedBodyPort.RightBreast:
                return ap.TryGetComp<Comp_PortableBreastPump>() != null
                    || lp?.blocksBreastsWhenLocked == true
                    || RjwBondageHelper.ApparelBlocksBreasts(ap);

            case UnifiedBodyPort.Penis:
                return ap.TryGetComp<Comp_PortableCumPump>() != null
                    || lp?.blocksPenisWhenLocked == true
                    || bg?.blocks_penis == true;

            case UnifiedBodyPort.Vagina:
                return ap.TryGetComp<Comp_PortableVaginaPump>() != null
                    || lp?.blocksVaginaWhenLocked == true
                    || bg?.blocks_vagina == true
                    || ap.def?.defName == "Cumpilation_Apparel_Plug"
                    || ap.TryGetComp<Cumpilation.Leaking.Comp_SealCum>() != null;

            case UnifiedBodyPort.Urethra:
                return ap.TryGetComp<Comp_Catheter>() != null
                    || lp?.blocksUrethraWhenLocked == true
                    || (BodyFluidDefOf.BodyFluid_UrethralInsertable != null && ap.def?.apparel?.layers?.Contains(BodyFluidDefOf.BodyFluid_UrethralInsertable) == true)
                    || ap.def?.defName == "ChastityBelt"
                    || ap.def?.defName == "ChastityCage"
                    || ap.TryGetComp<Comp_PortableCumPump>() != null
                    || ap.TryGetComp<Comp_PortableVaginaPump>() != null;

            case UnifiedBodyPort.Anus:
                return ap.def is anal_plug_def
                    || lp?.blocksAnusWhenLocked == true
                    || bg?.blocks_anus == true;

            case UnifiedBodyPort.Head:
                return lp?.blocksOralWhenLocked == true
                    || bg?.blocks_oral == true;

            default:
                return false;
        }
    }

    static bool DoesGearPhysicallyBlockPort(Apparel ap, UnifiedBodyPort port, bool locked)
    {
        var lp = ap.TryGetComp<Comp_LockableApparel>()?.LockProps;
        bondage_gear_def bg = ap.def as bondage_gear_def;
        switch (port)
        {
            case UnifiedBodyPort.LeftBreast:
            case UnifiedBodyPort.RightBreast:
                return (locked && lp?.blocksBreastsWhenLocked == true) || RjwBondageHelper.ApparelBlocksBreasts(ap);
            case UnifiedBodyPort.Penis:
                return (locked && lp?.blocksPenisWhenLocked == true) || bg?.blocks_penis == true;
            case UnifiedBodyPort.Vagina:
                return (locked && lp?.blocksVaginaWhenLocked == true) || bg?.blocks_vagina == true
                    || ap.def?.defName == "Cumpilation_Apparel_Plug"
                    || ap.TryGetComp<Cumpilation.Leaking.Comp_SealCum>() != null;
            case UnifiedBodyPort.Urethra:
                return (locked && lp?.blocksUrethraWhenLocked == true)
                    || ap.TryGetComp<Comp_Catheter>() != null
                    || ap.TryGetComp<Comp_PortableCumPump>() != null
                    || ap.TryGetComp<Comp_PortableVaginaPump>() != null;
            case UnifiedBodyPort.Anus:
                return ap.def is anal_plug_def || bg?.blocks_anus == true || (locked && lp?.blocksAnusWhenLocked == true);
            case UnifiedBodyPort.Head:
                return bg?.blocks_oral == true || (locked && lp?.blocksOralWhenLocked == true);
            default:
                return false;
        }
    }

    static bool IsInnerDevice(Apparel ap, UnifiedBodyPort port)
    {
        if (ap.TryGetComp<Comp_PortableBreastPump>() != null) return true;
        if (ap.TryGetComp<Comp_PortableGenitalPumpBase>() != null) return true;
        if (ap.TryGetComp<Comp_Catheter>() != null) return true;
        if (ap.def is anal_plug_def) return true;
        if (ap.def?.defName == "Cumpilation_Apparel_Plug") return true;
        if (port == UnifiedBodyPort.Vagina && ap.TryGetComp<Cumpilation.Leaking.Comp_SealCum>() != null) return true;
        return false;
    }

    static bool IsGearLocked(Apparel gear)
    {
        if (gear == null) return false;
        Comp_LockableApparel lc = gear.TryGetComp<Comp_LockableApparel>();
        if (lc != null) return lc.IsLocked;
        try { return RjwBondageHelper.Active && gear.has_lock(); }
        catch { return false; }
    }

    static void CheckKeyForGear(Pawn actor, Apparel gear, ref bool hasAll, ref bool hasPhysical)
    {
        if (actor == null || gear == null)
        {
            hasAll = false;
            hasPhysical = false;
            return;
        }
        if (!RjwBondageHelper.HasMatchingHolokey(actor, gear))
            hasAll = false;
        if (!RjwBondageHelper.HasMatchingPhysicalHolokey(actor, gear))
            hasPhysical = false;
    }

    static bool IsPortFullyAssimilated(Pawn target, UnifiedBodyPort port)
        => port != UnifiedBodyPort.None && FluidInfusionUtility.IsPartFullyAssimilated(target, port);

    static bool IsActorRemoteCapable(Pawn actor, Pawn target, UnifiedBodyPort port)
    {
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target))
            return true;
        if (LatexDualResonanceHelper.TryGetMutualPartner(target, out Pawn partner, out _, out _) && partner == actor)
            return IsPortFullyAssimilated(target, port);
        return false;
    }

    static string DefaultFailKey(UnifiedBodyPort port) => port switch
    {
        UnifiedBodyPort.LeftBreast or UnifiedBodyPort.RightBreast => AccessPolicyCore.FailBreastLocked,
        UnifiedBodyPort.Penis or UnifiedBodyPort.Vagina => AccessPolicyCore.FailGenitalLocked,
        UnifiedBodyPort.Anus => AccessPolicyCore.FailAnusBlocked,
        UnifiedBodyPort.Urethra => AccessPolicyCore.FailUrethraLocked,
        UnifiedBodyPort.Head => AccessPolicyCore.FailMouthBlocked,
        _ => AccessPolicyCore.FailBreastLocked
    };

    public static bool IsPortLocked(Pawn target, UnifiedBodyPort port)
    {
        if (target == null || port == UnifiedBodyPort.None) return false;
        for (int i = 0; i < SinglePortOrder.Length; i++)
        {
            UnifiedBodyPort single = SinglePortOrder[i];
            if ((port & single) == 0) continue;
            if (GetPortFacts(target, single, actor: null).HasAnyPartOrInnerLock)
                return true;
        }
        return false;
    }

    /// <summary>按操作者权限判定端口是否视为上锁（持钥人或远程控制权人放行，无钥人/兄妹互锁拦截）。</summary>
    public static bool IsPortLockedForActor(Pawn target, UnifiedBodyPort port, Pawn actor)
    {
        if (target == null || port == UnifiedBodyPort.None) return false;
        for (int i = 0; i < SinglePortOrder.Length; i++)
        {
            UnifiedBodyPort single = SinglePortOrder[i];
            if ((port & single) == 0) continue;
            PortLockFacts f = GetPortFacts(target, single, actor);
            if (!f.HasAnyPartOrInnerLock) continue;
            if (actor == null || f.BlockedBySiblingMutualLock || (!f.ActorHoldsAllKeys && !f.ActorCanRemoteControl))
                return true;
        }
        return false;
    }

    /// <summary>端口是否被锁闭以致无法正常使用（排除「开启但锁定」状态）。</summary>
    public static bool IsPortLockedShut(Pawn target, UnifiedBodyPort port)
    {
        if (target == null || port == UnifiedBodyPort.None) return false;
        for (int i = 0; i < SinglePortOrder.Length; i++)
        {
            UnifiedBodyPort single = SinglePortOrder[i];
            if ((port & single) == 0) continue;
            PortLockFacts f = GetPortFacts(target, single, actor: null);
            if (f.HasInnerLock || (f.HasPartLock && !f.IsOpen))
                return true;
        }
        return false;
    }

    public static bool AnyPortLockedOrBlocked(Pawn pawn)
    {
        if (pawn == null) return false;
        return IsPortLocked(pawn, UnifiedBodyPort.Head)
            || IsPortBlocked(pawn, UnifiedBodyPort.Breasts)
            || IsPortBlocked(pawn, UnifiedBodyPort.Genitals)
            || IsPortLocked(pawn, UnifiedBodyPort.Urethra)
            || IsPortBlocked(pawn, UnifiedBodyPort.Anus);
    }

    public static bool HasBreastAccessGate(Pawn wearer)
    {
        if (wearer == null) return false;
        if (RjwBondageHelper.GetWornLockedPortablePump(wearer) != null)
            return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(wearer);
        if (nano != null && nano.BreastsLocked && !nano.OpenBreasts)
            return true;
        return IsPortLocked(wearer, UnifiedBodyPort.Breasts);
    }

    public static bool HasGenitalAccessGate(Pawn wearer)
        => wearer != null && (RjwBondageHelper.GetWornLockedGenitalPump(wearer) != null
            || IsPortBlocked(wearer, UnifiedBodyPort.Genitals));

    public static bool IsCatheterLocked(Pawn target)
        => CatheterUtility.TryGetActiveCatheter(target, out _, out bool cathLocked, out _, out _) && cathLocked;

    public static bool IsRemoteControlAllowed(Pawn actor, Pawn target, UnifiedBodyPort port = UnifiedBodyPort.None)
    {
        if (actor == null || target == null || actor == target) return false;
        if (port == UnifiedBodyPort.None)
            return LatexAssimilationSystem.CanProducerRemoteControl(actor, target);
        if (!IsPortFullyAssimilated(target, port)) return false;
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target))
            return true;
        return LatexDualResonanceHelper.TryGetMutualPartner(target, out Pawn partner, out _, out _) && partner == actor;
    }

    public static bool IsAuthorizedKeyholder(Pawn actor, Pawn target, UnifiedBodyPort port = UnifiedBodyPort.All)
    {
        if (actor == null || target == null) return false;
        if (actor == target)
            return HoldsAllRequiredKeys(actor, target, port, physicalOnly: true);
        return IsRemoteControlAllowed(actor, target, port)
            || HoldsAllRequiredKeys(actor, target, port, physicalOnly: false);
    }

    public static bool HasAnyLockedGear(Pawn target)
    {
        var worn = target?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
            if (nano != null && nano.IsHololocked) return true;
            if (IsGearLocked(ap)) return true;
        }
        return false;
    }

    public static string ResolveLockKeyholderDisplay(Pawn target, UnifiedBodyPort port)
    {
        if (target == null) return "BodyFluid.KeyholderFallback".Translate();

        if (SiblingBondUtility.TryGetAdultSiblingPartner(target, out Pawn partner) && partner != null)
        {
            var gc = GameComponent_SiblingBond.Instance;
            if (gc != null && gc.TryGet(target, partner, out GameComponent_SiblingBond.PairRecord rec)
                && (rec.twinMutualLock || SiblingBondState.GetStage(target, partner) >= SiblingBondStage.Contracted))
            {
                return partner.LabelShort;
            }
        }

        var names = new List<string>(3);
        void TryAddCandidate(Pawn cand)
        {
            if (names.Count >= 3 || cand == null || cand.Dead || cand.Destroyed || !cand.RaceProps.Humanlike) return;
            if (!IsAuthorizedKeyholder(cand, target, port)) return;
            string n = cand.LabelShort;
            if (!string.IsNullOrEmpty(n) && !names.Contains(n))
                names.Add(n);
        }

        TryAddCandidate(target);
        Map map = target.MapHeld ?? Find.CurrentMap;
        if (map?.mapPawns != null)
        {
            var colonists = map.mapPawns.FreeColonistsSpawned;
            if (colonists != null)
            {
                for (int i = 0; i < colonists.Count && names.Count < 3; i++)
                    TryAddCandidate(colonists[i]);
            }
            var all = map.mapPawns.AllPawnsSpawned;
            if (all != null)
            {
                for (int i = 0; i < all.Count && names.Count < 3; i++)
                    TryAddCandidate(all[i]);
            }
        }
        if (names.Count > 0)
            return string.Join(", ", names);

        var worn = target.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null) continue;
                Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
                if (lc == null || !lc.IsLocked) continue;
                Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
                bool covers = nano != null || GearCoversPort(ap, port);
                if (!covers)
                {
                    for (int s = 0; s < SinglePortOrder.Length; s++)
                    {
                        if ((port & SinglePortOrder[s]) != 0 && GearCoversPort(ap, SinglePortOrder[s]))
                        {
                            covers = true;
                            break;
                        }
                    }
                }
                if (!covers) continue;
                if (lc.LockProducer != null && !string.IsNullOrEmpty(lc.LockProducer.LabelShort))
                    return lc.LockProducer.LabelShort;
                if (!string.IsNullOrEmpty(lc.LockName))
                    return lc.LockName;
            }
        }

        return "BodyFluid.KeyholderFallback".Translate();
    }
}
