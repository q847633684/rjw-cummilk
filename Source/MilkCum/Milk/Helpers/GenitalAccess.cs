using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

/// <summary>生殖器接触动作。见 记忆库/逻辑.md §12.17。</summary>
public enum GenitalAccessKind
{
    Contact,
    Deflate,
    ExtractCum,
    TogglePump,
}

/// <summary>
/// 精/阴侧权限门面：密封/钥 → 关吸精/吸阴泵；Prepare=关泵+临时开锁。
/// TogglePump → <see cref="BondagePumpToggleAuth"/>。对称 <see cref="BreastAccess"/>。
/// </summary>
public static class GenitalAccess
{
    public static bool WearerHasAccessGate(Pawn wearer)
    {
        if (wearer == null) return false;
        if (RjwBondageHelper.GetWornLockedGenitalPump(wearer) != null) return true;
        if (wearer.apparel?.WornApparel == null) return false;
        for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
        {
            Apparel a = wearer.apparel.WornApparel[i];
            if (RjwBondageHelper.ApparelBlocksGenitals(a)) return true;
        }
        return false;
    }

    /// <summary>封精钥门 + 开着的吸精/吸阴泵能否被关掉。</summary>
    public static bool CanReachGenitals(Pawn actor, Pawn wearer, out string failKey)
        => AccessGate.CanReachGenitals(actor, wearer, ignoreMasterLock: true, out failKey);

    public static bool Can(GenitalAccessKind kind, Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        if (actor == null || wearer == null)
        {
            failKey = "MilkCum.FailGenitalChastityLocked";
            return false;
        }

        if (kind == GenitalAccessKind.TogglePump)
        {
            Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(wearer, lockedOnly: true);
            if (pump == null)
            {
                failKey = "MilkCum.PortableCumPumpToggleDenied";
                return false;
            }
            if (AccessGate.IsGearLocked(pump) && !AccessGate.HoldsLockedGearKey(actor, pump))
            {
                failKey = pump.TryGetComp<Comp_PortableVaginaPump>() != null
                    ? "MilkCum.PortableVaginaPumpNeedKeyOperator"
                    : "MilkCum.PortableCumPumpNeedKeyOperator";
                return false;
            }
            return true;
        }

        return AccessGate.Can(AccessGateAction.Contact, actor, wearer, out failKey, AccessGatePart.Genitals);
    }

    public static bool ShouldFail(Pawn actor, Pawn wearer)
        => !CanReachGenitals(actor, wearer, out _);

    public static IEnumerable<Toil> Prepare(Pawn actor, Pawn wearer, JobDriver driver)
    {
        AccessGateSession session = new AccessGateSession();
        yield return Toils_General.Do(delegate
        {
            if (!AccessGate.TryPrepare(AccessGateAction.Contact, actor, wearer, AccessGatePart.Genitals, session))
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

    /// <summary>取精/私处手术等非 Toil：与普通挤奶同一套第 3 关清障（AccessGate.TryPrepare：真解锁 + 真脱除，失败自动回滚）；结束调 EndImmediateSession。</summary>
    public static bool TryBeginImmediateSession(Pawn actor, Pawn wearer, AccessGateSession session)
    {
        if (session == null) return false;
        return AccessGate.TryPrepare(AccessGateAction.Contact, actor, wearer, AccessGatePart.Genitals, session);
    }

    /// <summary>手术结束：正常结束语义的 Restore（关回本次打开的开口；真解锁的部位锁与真脱除的装备不恢复）。</summary>
    public static void EndImmediateSession(AccessGateSession session)
    {
        AccessGate.Restore(session);
    }
}
