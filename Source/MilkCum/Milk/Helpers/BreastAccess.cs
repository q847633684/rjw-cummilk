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
    {
        if (wearer == null) return false;
        if (RjwBondageHelper.GetWornLockedPortablePump(wearer) != null)
            return true;
        // 纳米活体衣胸锁且未开口：佩戴者侧门禁（灰勾 / 自机挤提示）
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(wearer);
        if (nano != null && nano.BreastsLocked && !nano.OpenBreasts)
            return true;
        // 其他锁定封胸装备（贞操类 / 带锁拘束覆盖胸部）
        if (RjwBondageHelper.IsBreastChastityLocked(wearer))
            return true;
        return false;
    }

    /// <summary>密封门 + 开着的泵能否被 actor 关掉。指定窗灰勾与 Job 预检共用。</summary>
    public static bool CanReachBreasts(Pawn actor, Pawn wearer, out string failKey)
        => AccessGate.CanReachBreasts(actor, wearer, out failKey);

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
            if (AccessGate.IsGearLocked(pump) && !AccessGate.HoldsLockedGearKey(actor, pump))
            {
                failKey = "MilkCum.PortablePumpNeedKeyOperator";
                return false;
            }
            return true;
        }

        AccessGateAction action = kind switch
        {
            BreastAccessKind.Suckle => AccessGateAction.Suckle,
            BreastAccessKind.HandMilk => AccessGateAction.HandMilk,
            BreastAccessKind.MachineMilk => AccessGateAction.MachineMilk,
            BreastAccessKind.MilkOther => AccessGateAction.MilkOther,
            BreastAccessKind.BreastCare => AccessGateAction.BreastCare,
            BreastAccessKind.Contact => AccessGateAction.Contact,
            BreastAccessKind.BreastfeedSelf => AccessGateAction.Contact,
            _ => AccessGateAction.Contact,
        };
        return AccessGate.Can(action, actor, wearer, out failKey, AccessGatePart.Breasts);
    }

    static bool PassesWhitelist(BreastAccessKind kind, Pawn actor, Pawn wearer, out string failKey)
    {
        AccessGateAction action = kind switch
        {
            BreastAccessKind.Suckle => AccessGateAction.Suckle,
            BreastAccessKind.HandMilk => AccessGateAction.HandMilk,
            BreastAccessKind.MachineMilk => AccessGateAction.MachineMilk,
            BreastAccessKind.MilkOther => AccessGateAction.MilkOther,
            BreastAccessKind.BreastCare => AccessGateAction.BreastCare,
            _ => AccessGateAction.Contact,
        };
        return AccessGate.PassesWillingness(action, actor, wearer, out failKey);
    }

    /// <summary>Job 进行中失败：密封或无法关泵。</summary>
    public static bool ShouldFail(Pawn actor, Pawn wearer)
        => !CanReachBreasts(actor, wearer, out _);

    /// <summary>关泵 →（运行时）采样密封 → 临时开锁读条；结束 Job 重锁并恢复本次为让路而关的泵。</summary>
    public static IEnumerable<Toil> Prepare(Pawn actor, Pawn wearer, JobDriver driver)
    {
        // 统一走 AccessGate：停泵→开口/拆障→临时开锁；结束倒序恢复
        AccessGateSession session = new AccessGateSession();
        yield return Toils_General.Do(delegate
        {
            if (!AccessGate.TryPrepare(AccessGateAction.Contact, actor, wearer, AccessGatePart.Breasts, session))
            {
                driver.EndJobWith(JobCondition.Incompletable);
                return;
            }
        });
        driver.AddFinishAction(delegate
        {
            AccessGate.Restore(session);
        });
    }

    /// <summary>亲喂等非 Toil：与普通挤奶同一套第 3 关清障（AccessGate.TryPrepare：真解锁 + 真脱除，失败自动回滚）；结束调 EndImmediateSession。</summary>
    public static bool TryBeginImmediateSession(Pawn actor, Pawn wearer, AccessGateSession session)
    {
        if (session == null) return false;
        return AccessGate.TryPrepare(AccessGateAction.Suckle, actor, wearer, AccessGatePart.Breasts, session);
    }

    /// <summary>亲喂结束：正常结束语义的 Restore（关回本次打开的开口；真解锁的部位锁与真脱除的装备不恢复）。</summary>
    public static void EndImmediateSession(AccessGateSession session)
    {
        AccessGate.Restore(session);
    }


    /// <summary>指定窗：对方因无钥/关不了泵而灰勾。</summary>
    public static bool UiLocksOther(Pawn producer, Pawn other)
        => WearerHasAccessGate(producer) && !CanReachBreasts(other, producer, out _);
}
