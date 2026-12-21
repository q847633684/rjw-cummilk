using System;
using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.RJW;

/// <summary>
/// 钥匙临时开锁 Toil。collect 必须在<strong>运行时</strong>调用（不可在 MakeNewToils 枚举阶段采样）：
/// 带锁泵开着时尚未密封，关泵后才进入 Collect 条件。见 记忆库/逻辑.md §12.17。
/// </summary>
public static class BondageMilkingToils
{
    public static IEnumerable<Toil> MaybeTempUnlock(Pawn actor, Pawn wearer, JobDriver driver)
        => MaybeTempUnlockCore(actor, wearer, driver, RjwBondageHelper.CollectSealsNeedingUnlock);

    /// <summary>精侧：关着的吸精泵 + 其它挡精 Hololock 件。</summary>
    public static IEnumerable<Toil> MaybeTempUnlockGenital(Pawn actor, Pawn wearer, JobDriver driver)
        => MaybeTempUnlockCore(actor, wearer, driver, RjwBondageHelper.CollectGenitalSealsNeedingUnlock);

    static IEnumerable<Toil> MaybeTempUnlockCore(
        Pawn actor, Pawn wearer, JobDriver driver, Action<Pawn, Pawn, List<Apparel>> collect)
    {
        // 闭包列表：由下方 gather Toil 在执行时填充，禁止在枚举阶段 collect
        List<Apparel> seals = new(2);
        List<Apparel> nativeTempUnlocked = new(2);

        yield return Toils_General.Do(delegate
        {
            seals.Clear();
            nativeTempUnlocked.Clear();
            collect(actor, wearer, seals);
        });

        Toil afterUnlock = Toils_General.Do(delegate { });
        yield return Toils_Jump.JumpIf(afterUnlock, () => seals.Count == 0);

        Toil wait = Toils_General.Wait(RjwBondageHelper.TempUnlockTicks);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return Toils_General.Do(delegate
        {
            for (int i = 0; i < seals.Count; i++)
            {
                Apparel gear = seals[i];
                if (gear == null || gear.Destroyed) continue;
                Comp_LockableApparel lc = gear.TryGetComp<Comp_LockableApparel>();
                if (lc != null && lc.IsLocked)
                {
                    // 本 mod 锁具：真解锁（保留密钥配对和产主），结束时不复锁
                    lc.UnlockForAccess();
                }
                else
                {
                    // RJW 原生无锁组件装备：兜底临时开锁
                    RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
                    nativeTempUnlocked.Add(gear);
                }
            }
            RjwBondageHelper.TryGiveKeyholderRelief(actor, wearer);
        });
        yield return afterUnlock;

        driver.AddFinishAction(delegate
        {
            for (int i = 0; i < nativeTempUnlocked.Count; i++)
                RjwBondageHelper.EndTemporaryUnlock(nativeTempUnlocked[i]);
        });
    }
}
