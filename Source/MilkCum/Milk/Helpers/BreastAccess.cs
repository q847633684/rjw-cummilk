using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

/// <summary>胸部接触动作（指定窗 / AI / 菜单 / Job 共用）。见 记忆库/逻辑.md §12.17。</summary>
public enum BreastAccessKind
{
    /// <summary>仅密封+关泵门（名单已由调用方检查）。</summary>
    Contact,
    Suckle,
    HandMilk,
    MachineMilk,
    /// <summary>手挤或机挤任一侧名单（他人挤奶 WorkGiver）。</summary>
    MilkOther,
    BreastCare,
    BreastfeedSelf,
    TogglePump,
}

/// <summary>
/// 胸部权限门面：名单 → 束臂 → 密封/钥 → 关泵能力；Prepare=关泵+临时开锁。
/// 泵开关（TogglePump）→ BondagePumpToggleAuth（仅 Holokey）。见 记忆库/逻辑.md §12.17。
/// </summary>
public static class BreastAccess
{
    /// <summary>穿戴带锁吸奶泵（开或关都算有门禁 UI）。</summary>
    public static bool WearerHasAccessGate(Pawn wearer)
        => RjwBondageHelper.GetWornLockedPortablePump(wearer) != null;

    /// <summary>密封门 + 开着的泵能否被 actor 关掉。指定窗灰勾与 Job 预检共用。</summary>
    public static bool CanReachBreasts(Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        if (actor == null || wearer == null)
        {
            failKey = "MilkCum.FailBreastChastityLocked";
            return false;
        }
        if (!NanoBodysuitUtility.CanQueryBreastAccess(wearer))
        {
            failKey = "MilkCum.NanoSuitBodyLocked";
            return false;
        }
        if (!RjwBondageHelper.CanAccessBreasts(actor, wearer, out failKey))
            return false;
        if (!Comp_PortableBreastPump.CanActorStopPumpForAccess(wearer, actor))
        {
            failKey = "MilkCum.FailBreastChastityLocked";
            return false;
        }
        return true;
    }

    /// <summary>完整动作可否（含名单/自挤勾选）。RefuseMilking 等由调用方另判。</summary>
    public static bool Can(BreastAccessKind kind, Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        if (actor == null || wearer == null)
        {
            failKey = "MilkCum.FailBreastChastityLocked";
            return false;
        }

        if (kind == BreastAccessKind.TogglePump)
        {
            Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(wearer);
            if (pump == null || pump.TryGetComp<Comp_PortableBreastPump>() is not { } comp || !comp.IsLockedPump)
            {
                failKey = "MilkCum.PortablePumpToggleDenied";
                return false;
            }
            if (!RjwBondageHelper.HasMatchingHolokey(actor, pump))
            {
                failKey = "MilkCum.PortablePumpNeedKeyOperator";
                return false;
            }
            return true;
        }

        if (kind == BreastAccessKind.BreastCare || kind == BreastAccessKind.HandMilk)
        {
            if (RjwBondageHelper.WearingArmbinder(actor))
            {
                failKey = "MilkCum.FailArmbinderHands";
                return false;
            }
        }

        if (!PassesWhitelist(kind, actor, wearer, out failKey))
            return false;

        return CanReachBreasts(actor, wearer, out failKey);
    }

    static bool PassesWhitelist(BreastAccessKind kind, Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        var milk = wearer.CompMilkCumMilkable();
        var ms = milk?.MilkSettings;

        switch (kind)
        {
            case BreastAccessKind.Contact:
            case BreastAccessKind.BreastfeedSelf:
                return true;
            case BreastAccessKind.Suckle:
                if (actor == wearer) return true;
                if (!MilkPermissionExtensions.IsAllowedSuckler(wearer, actor))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;
            case BreastAccessKind.HandMilk:
                if (actor == wearer)
                {
                    if (ms?.allowSelfHand != true)
                    {
                        failKey = "MilkCum.FailNotOnMilkList";
                        return false;
                    }
                    return true;
                }
                if (!MilkPermissionExtensions.IsAllowedHandMilker(wearer, actor))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;
            case BreastAccessKind.MachineMilk:
                if (actor == wearer)
                {
                    if (ms?.allowSelfMachine != true)
                    {
                        failKey = "MilkCum.FailNotOnMilkList";
                        return false;
                    }
                    return true;
                }
                if (!MilkPermissionExtensions.IsAllowedMachineMilker(wearer, actor))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;
            case BreastAccessKind.MilkOther:
                if (actor == wearer)
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                if (!MilkPermissionExtensions.IsAllowedHandMilker(wearer, actor)
                    && !MilkPermissionExtensions.IsAllowedMachineMilker(wearer, actor))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;
            case BreastAccessKind.BreastCare:
                return true;
            default:
                return true;
        }
    }

    /// <summary>Job 进行中失败：密封或无法关泵。</summary>
    public static bool ShouldFail(Pawn actor, Pawn wearer)
        => !CanReachBreasts(actor, wearer, out _);

    /// <summary>关泵 →（运行时）采样密封 → 临时开锁读条；结束 Job 重锁并恢复本次为让路而关的泵。</summary>
    public static IEnumerable<Toil> Prepare(Pawn actor, Pawn wearer, JobDriver driver)
    {
        bool resumePump = false;
        yield return Toils_General.Do(delegate
        {
            if (!NanoBodysuitUtility.TryOpenBodyForAccess(wearer, driver.job?.def, out string failKey))
            {
                if (!failKey.NullOrEmpty())
                    Messages.Message(failKey.Translate(), actor, MessageTypeDefOf.RejectInput, false);
                driver.EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (!Comp_PortableBreastPump.TryStopPumpForAccess(wearer, actor, out bool wasOn))
            {
                driver.EndJobWith(JobCondition.Incompletable);
                return;
            }
            resumePump = wasOn;
        });
        foreach (Toil t in BondageMilkingToils.MaybeTempUnlock(actor, wearer, driver))
            yield return t;
        driver.AddFinishAction(delegate
        {
            Comp_PortableBreastPump.TryResumePumpAfterAccess(wearer, resumePump);
        });
    }

    /// <summary>亲喂等非 Toil：关泵 + 立即临时开锁；finish 调 EndImmediateSession。对称精侧。</summary>
    public static bool TryBeginImmediateSession(Pawn actor, Pawn wearer, List<Apparel> unlockedOut, out bool resumePump)
    {
        resumePump = false;
        unlockedOut?.Clear();
        if (!CanReachBreasts(actor, wearer, out _)) return false;
        if (!NanoBodysuitUtility.TryOpenBodyForAccess(wearer, NanoBodyForm.Robe, out _)) return false;
        if (!Comp_PortableBreastPump.TryStopPumpForAccess(wearer, actor, out resumePump)) return false;
        if (unlockedOut == null) return true;
        RjwBondageHelper.CollectSealsNeedingUnlock(actor, wearer, unlockedOut);
        for (int i = 0; i < unlockedOut.Count; i++)
        {
            Apparel gear = unlockedOut[i];
            if (gear == null || gear.Destroyed) continue;
            RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
        }
        if (unlockedOut.Count > 0)
            RjwBondageHelper.TryGiveKeyholderRelief(actor, wearer);
        return true;
    }

    public static void EndImmediateSession(List<Apparel> unlocked, Pawn wearer, bool resumePump)
    {
        if (unlocked != null)
        {
            for (int i = 0; i < unlocked.Count; i++)
                RjwBondageHelper.EndTemporaryUnlock(unlocked[i]);
            unlocked.Clear();
        }
        Comp_PortableBreastPump.TryResumePumpAfterAccess(wearer, resumePump);
    }

    /// <summary>指定窗：对方因无钥/关不了泵而灰勾。</summary>
    public static bool UiLocksOther(Pawn producer, Pawn other)
        => WearerHasAccessGate(producer) && !CanReachBreasts(other, producer, out _);
}
