using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Comps;

/// <summary>单 Def 动态全息锁属性（替代旧的复制 Locked* ThingDef 模式）。</summary>
public class CompProperties_LockableApparel : CompProperties
{
    public bool blocksBreastsWhenLocked;
    public bool blocksPenisWhenLocked;
    public bool blocksVaginaWhenLocked;
    public bool blocksAnusWhenLocked;
    public bool blocksOralWhenLocked;
    public bool blocksHandsWhenLocked;
    public bool givesBoundMoodletWhenLocked;

    public bool hasLockedPumpStats;
    public float lockedUnitsPerHour = -1f;
    public float lockedLetdownMult = -1f;
    public float lockedFluidPerHour = -1f;
    public bool hasLockedInflammationPulse;
    public float lockedInflammationPulse;

    public CompProperties_LockableApparel()
    {
        compClass = typeof(Comp_LockableApparel);
    }
}

/// <summary>
/// 单 Def 动态锁组件：全局严格唯一密钥（1 枚实体 Holokey 或经手术植入 1 人脑内 NeuralKeyring）。
/// 加锁/解锁均就地修改状态，不销毁或重建衣物（保留品质、耐久、颜色、穿戴者、纳米形态）。
/// 实体 Holokey 任何人都可直接解锁脱下；脑内密钥仅授予日常控制权限，解绑须走双人神经解绑手术。
/// </summary>
[StaticConstructorOnStartup]
public class Comp_LockableApparel : ThingComp
{
    bool isLocked;
    string lockName;
    string lockKey;
    Pawn lockProducer;

    public CompProperties_LockableApparel LockProps => (CompProperties_LockableApparel)props;
    public bool IsLocked => isLocked;
    public string LockName => lockName;
    public string LockKey => lockKey;
    public Pawn LockProducer => lockProducer;

    public static bool IsLockedApparel(Apparel apparel)
        => apparel?.TryGetComp<Comp_LockableApparel>()?.IsLocked == true;

    public static string GetKey(Apparel apparel)
        => apparel?.TryGetComp<Comp_LockableApparel>() is { IsLocked: true } c ? c.lockKey : null;

    public static string GetName(Apparel apparel)
        => apparel?.TryGetComp<Comp_LockableApparel>() is { IsLocked: true } c ? c.lockName : null;

    public float GetEffectiveUnitsPerHour(float fallback)
        => isLocked && (LockProps.hasLockedPumpStats || LockProps.lockedUnitsPerHour >= 0f) && LockProps.lockedUnitsPerHour >= 0f
            ? LockProps.lockedUnitsPerHour
            : fallback;

    public float GetEffectiveLetdownMult(float fallback)
        => isLocked && (LockProps.hasLockedPumpStats || LockProps.lockedLetdownMult >= 0f) && LockProps.lockedLetdownMult >= 0f
            ? LockProps.lockedLetdownMult
            : fallback;

    public float GetEffectiveFluidPerHour(float fallback)
        => isLocked && (LockProps.hasLockedPumpStats || LockProps.lockedFluidPerHour >= 0f) && LockProps.lockedFluidPerHour >= 0f
            ? LockProps.lockedFluidPerHour
            : fallback;

    public float GetEffectiveInflammationPulse(float fallback)
        => isLocked && LockProps.hasLockedInflammationPulse
            ? LockProps.lockedInflammationPulse
            : fallback;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref isLocked, "MilkCum.LockIsLocked", false);
        Scribe_Values.Look(ref lockName, "MilkCum.LockName");
        Scribe_Values.Look(ref lockKey, "MilkCum.LockKey");
        Scribe_References.Look(ref lockProducer, "MilkCum.LockProducer", saveDestroyedThings: true);
    }

    public override bool AllowStackWith(Thing t)
    {
        if (isLocked) return false;
        if (t?.TryGetComp<Comp_LockableApparel>()?.IsLocked == true) return false;
        return base.AllowStackWith(t);
    }

    public override string TransformLabel(string label)
    {
        if (isLocked && !lockName.NullOrEmpty())
            return label + " \"" + lockName + "\"";
        return label;
    }

    public override string CompInspectStringExtra()
    {
        string resLine = (parent as Apparel)?.Wearer is Pawn wearer
            ? LatexDualResonanceHelper.BuildInspectLine(wearer, parent as Apparel)
            : null;
        if (!isLocked) return resLine;
        string engraving = "MilkCum.Lock.InspectEngraving".Translate(lockName ?? "?");
        string keyText = "MilkCum.Lock.InspectKey".Translate(lockKey ?? "?");
        string baseText = lockProducer != null
            ? engraving + "\n" + keyText + "\n" + "MilkCum.ItemProducer".Translate(lockProducer.LabelShort)
            : engraving + "\n" + keyText;
        return resLine != null ? baseText + "\n" + resLine : baseText;
    }

    /// <summary>派发 1.5 秒原地读条安装全息锁任务（未生成或无任务器时回退直锁）。</summary>
    public static bool TryOrderInstallLockJob(Pawn actor, Apparel targetApparel, Thing hololock)
    {
        if (actor == null || targetApparel == null || targetApparel.Destroyed) return false;
        if (hololock == null || hololock.Destroyed) return false;
        Comp_LockableApparel lockComp = targetApparel.TryGetComp<Comp_LockableApparel>();
        if (lockComp == null || lockComp.IsLocked) return false;

        JobDef jobDef = MilkCumDefOf.MilkCum_InstallHololock;
        if (jobDef != null && actor.jobs != null && actor.Spawned)
        {
            Thing targetA = (Thing)targetApparel.Wearer ?? targetApparel;
            Job job = JobMaker.MakeJob(jobDef, targetA, hololock, targetApparel);
            job.count = 1;
            return actor.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }
        return lockComp.LockWithNewKey(actor, hololock);
    }

    /// <summary>安装全息锁并生成全新 32 位大写十六进制随机密钥，始终发出 1 枚实体 Holokey（仅可通过手术入脑）。</summary>
    public bool LockWithNewKey(Pawn actor, Thing consumedHololock = null)
    {
        if (!RjwBondageHelper.Active || isLocked) return false;
        if (consumedHololock != null && consumedHololock.Destroyed) return false;

        string newKey = GenerateHexKey32();
        string newName = GenerateEngravedName(newKey);
        Pawn producer = parent.TryGetComp<CompShowProducer>()?.producer;

        if (consumedHololock != null)
            ConsumeOne(consumedHololock);

        isLocked = true;
        lockName = newName;
        lockKey = newKey;
        lockProducer = producer;
        RjwBondageHelper.EndTemporaryUnlock(parent as Apparel);
        MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);

        Comp_NanoBodysuit nano = parent.TryGetComp<Comp_NanoBodysuit>();
        if (nano != null)
        {
            nano.SetHoodLocked(true);
            nano.SetBreastsLocked(true);
            nano.SetGenitalsLocked(true);
            nano.SetAnusLocked(true);
            nano.SetUrethraLocked(true);
        }

        Thing holokey = RjwBondageHelper.CreateStampedHolokey(lockName, lockKey, lockProducer);
        if (holokey != null)
        {
            if (!RjwBondageHelper.GiveThingToPawnOrDrop(holokey, actor, parent))
            {
                // 无法安置唯一钥匙时回滚加锁，避免无钥软锁。
                holokey.Destroy();
                isLocked = false;
                lockName = null;
                lockKey = null;
                lockProducer = null;
                MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
                if (nano != null)
                {
                    nano.SetHoodLocked(false);
                    nano.SetBreastsLocked(false);
                    nano.SetGenitalsLocked(false);
                    nano.SetAnusLocked(false);
                    nano.SetUrethraLocked(false);
                }
                return false;
            }
        }

        Messages.Message("MilkCum.Lock.LockedWithKey".Translate(parent.LabelCap, lockName),
            actor ?? parent, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    /// <summary>完全解锁：销毁实体钥匙或（仅 allowNeuralKey=true 时）删除脑部条目，并退还 1 枚无配对干净 Hololock。</summary>
    public bool UnlockAndReturnLock(Pawn actor, Thing usedPhysicalKey = null, bool dropApparel = false, bool allowNeuralKey = true)
    {
        if (!RjwBondageHelper.Active || !isLocked) return false;

        string oldKey = lockKey;
        string oldName = lockName;

        if (!RjwBondageHelper.TryConsumeMatchingKey(actor, oldKey, usedPhysicalKey, allowNeuralKey))
            return false;

        ClearLockState();

        Thing cleanLock = RjwBondageHelper.CreateCleanHololock();
        if (cleanLock != null)
            RjwBondageHelper.GiveThingToPawnOrDrop(cleanLock, actor, parent);

        if (dropApparel && parent is Apparel ap && ap.Wearer != null)
            DropWornApparel(ap);

        Messages.Message("MilkCum.Lock.UnlockedRefund".Translate(parent.LabelCap, oldName ?? "?"),
            actor ?? parent, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    /// <summary>升级继承单把全息锁（不重建/消耗唯一密钥）。</summary>
    public void CopyLockFrom(Comp_LockableApparel source)
    {
        if (source == null || !source.IsLocked) return;
        isLocked = true;
        lockName = source.lockName;
        lockKey = source.lockKey;
        lockProducer = source.lockProducer;

        Comp_NanoBodysuit nano = parent.TryGetComp<Comp_NanoBodysuit>();
        if (nano != null)
        {
            Comp_NanoBodysuit srcNano = source.parent?.TryGetComp<Comp_NanoBodysuit>();
            if (srcNano != null)
            {
                nano.SetHoodLocked(srcNano.HoodLocked);
                nano.SetBreastsLocked(srcNano.BreastsLocked);
                nano.SetGenitalsLocked(srcNano.GenitalsLocked);
                nano.SetAnusLocked(srcNano.AnusLocked);
                nano.SetUrethraLocked(srcNano.UrethraLocked);
            }
            else
            {
                nano.SetHoodLocked(true);
                nano.SetBreastsLocked(true);
                nano.SetGenitalsLocked(true);
                nano.SetAnusLocked(true);
                nano.SetUrethraLocked(true);
            }
        }
    }

    /// <summary>
    /// 访问清障用的真解锁：清除锁态但保留锁名/密钥/产主，脱下的装备仍是原来那把钥匙的配对；
    /// 不消耗钥匙、不退还 Hololock。失败回滚时用 RelockAfterAccess 原样锁回。
    /// </summary>
    internal void UnlockForAccess()
    {
        if (!isLocked) return;
        isLocked = false;
        RjwBondageHelper.EndTemporaryUnlock(parent as Apparel);
        MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    /// <summary>访问清障失败回滚：把 UnlockForAccess 清掉的锁态原样锁回。</summary>
    internal void RelockAfterAccess()
    {
        if (isLocked || string.IsNullOrEmpty(lockKey)) return;
        isLocked = true;
        MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    /// <summary>在身手术原位替换前静默清除旧件锁字段（不退锁不丢件）。</summary>
    internal void ClearLockForReplacement()
    {
        isLocked = false;
        MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
        lockName = null;
        lockKey = null;
        lockProducer = null;
        RjwBondageHelper.EndTemporaryUnlock(parent as Apparel);
    }

    /// <summary>反软锁手术强拆：清除锁态、不退还 Hololock 并卸下衣物。</summary>
    public void ForceClearLockWithoutRefund(Pawn wearer)
    {
        ClearLockState();
        if (parent is Apparel ap && (wearer == null || ap.Wearer == wearer))
            DropWornApparel(ap);
    }

    void ClearLockState()
    {
        isLocked = false;
        MilkCum.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
        lockName = null;
        lockKey = null;
        lockProducer = null;
        RjwBondageHelper.EndTemporaryUnlock(parent as Apparel);

        Comp_NanoBodysuit nano = parent.TryGetComp<Comp_NanoBodysuit>();
        if (nano != null)
        {
            nano.SetHoodLocked(false);
            nano.SetBreastsLocked(false);
            nano.SetGenitalsLocked(false);
            nano.SetAnusLocked(false);
            nano.SetUrethraLocked(false);
        }
    }

    static void DropWornApparel(Apparel ap)
    {
        Pawn wearer = ap?.Wearer;
        if (wearer?.apparel == null) return;
        Map map = wearer.MapHeld;
        if (map != null)
            wearer.apparel.TryDrop(ap, out _, wearer.PositionHeld, false);
        else
            wearer.apparel.Remove(ap);
    }

    static void ConsumeOne(Thing t)
    {
        if (t == null || t.Destroyed) return;
        if (t.stackCount > 1)
        {
            t.SplitOff(1).Destroy();
            return;
        }
        RjwBondageHelper.RemoveAndDestroyThing(t);
    }

    static string GenerateHexKey32()
    {
        char[] chars = new char[32];
        const string Hex = "0123456789ABCDEF";
        for (int i = 0; i < 16; i++)
        {
            int b = Rand.RangeInclusive(0x00, 0xFF);
            chars[i * 2] = Hex[(b >> 4) & 0xF];
            chars[i * 2 + 1] = Hex[b & 0xF];
        }
        return new string(chars);
    }

    static string GenerateEngravedName(string key)
    {
        RulePackDef rule = DefDatabase<RulePackDef>.GetNamedSilentFail("EngravedName");
        if (rule != null)
            return NameGenerator.GenerateName(rule);
        return "LOCK-" + key.Substring(0, 6);
    }

    public static Thing FindAccessibleHololock(Pawn pawn, out Pawn lockOwner)
    {
        lockOwner = null;
        if (pawn == null || !RjwBondageHelper.Active) return null;
        ThingDef lockDef = RjwBondageHelper.HololockDef;
        if (lockDef == null) return null;

        Thing held = FindThingOfDefOnPawn(pawn, lockDef);
        if (held != null)
        {
            lockOwner = pawn;
            return held;
        }

        if (Find.Selector?.SelectedPawns != null)
        {
            var selected = Find.Selector.SelectedPawns;
            for (int i = 0; i < selected.Count; i++)
            {
                Pawn sel = selected[i];
                if (sel == null || sel == pawn) continue;
                Thing selHeld = FindThingOfDefOnPawn(sel, lockDef);
                if (selHeld != null)
                {
                    lockOwner = sel;
                    return selHeld;
                }
            }
        }

        Map map = pawn.MapHeld;
        if (map?.listerThings != null)
        {
            List<Thing> onMap = map.listerThings.ThingsOfDef(lockDef);
            for (int i = 0; i < onMap.Count; i++)
            {
                Thing t = onMap[i];
                if (t == null || t.Destroyed || !t.Spawned) continue;
                if (t.IsForbidden(pawn)) continue;
                if (!pawn.CanReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
                lockOwner = pawn;
                return t;
            }
        }
        return null;
    }

    public static Thing FindThingOfDefOnPawn(Pawn pawn, ThingDef def)
    {
        if (pawn == null || def == null) return null;
        if (pawn.carryTracker?.CarriedThing?.def == def)
            return pawn.carryTracker.CarriedThing;
        if (pawn.inventory?.innerContainer != null)
        {
            var list = pawn.inventory.innerContainer;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i]?.def == def) return list[i];
            }
        }
        return null;
    }

    static Pawn FindPhysicalKeyOperator(Apparel apparel, Pawn wearer)
    {
        if (wearer == null || apparel == null) return null;
        if (Find.Selector?.SelectedPawns != null)
        {
            var selected = Find.Selector.SelectedPawns;
            for (int i = 0; i < selected.Count; i++)
            {
                Pawn p = selected[i];
                if (p != null && RjwBondageHelper.HasMatchingPhysicalHolokey(p, apparel))
                    return p;
            }
        }
        if (RjwBondageHelper.HasMatchingPhysicalHolokey(wearer, apparel))
            return wearer;
        return null;
    }

    static Texture2D _lockIcon;
    static Texture2D LockIcon =>
        _lockIcon ??= ContentFinder<Texture2D>.Get("Things/Pawn/Humanlike/Apparel/Bondage/hololock", reportFailure: false)
            ?? BaseContent.BadTex;

    static Texture2D _unlockIcon;
    static Texture2D UnlockIcon =>
        _unlockIcon ??= ContentFinder<Texture2D>.Get("Things/Pawn/Humanlike/Apparel/Bondage/holokey", reportFailure: false)
            ?? BaseContent.BadTex;

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;

        if (!RjwBondageHelper.Active) yield break;
        if (parent is not Apparel ap) yield break;
        Pawn wearer = ap.Wearer;
        if (wearer == null || !wearer.IsColonistPlayerControlled) yield break;

        if (!isLocked)
        {
            Thing hololock = FindAccessibleHololock(wearer, out Pawn owner);
            if (hololock == null) yield break;
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.Lock.InstallLockGizmo".Translate(),
                defaultDesc = "MilkCum.Lock.InstallLockGizmoDesc".Translate(parent.LabelCap),
                icon = LockIcon,
                action = () =>
                {
                    Thing currentLock = FindAccessibleHololock(wearer, out Pawn currentOwner);
                    if (currentLock == null || isLocked) return;
                    Pawn actor = currentOwner ?? owner ?? wearer;
                    if (actor != wearer && !actor.CanReach(wearer, PathEndMode.Touch, Danger.Some))
                        return;
                    TryOrderInstallLockJob(actor, ap, currentLock);
                }
            };
        }
        else
        {
            Pawn keyOp = FindPhysicalKeyOperator(ap, wearer);
            if (keyOp == null) yield break;
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.Lock.UnlockGizmo".Translate(),
                defaultDesc = "MilkCum.Lock.UnlockGizmoDesc".Translate(parent.LabelCap, lockName ?? "?"),
                icon = UnlockIcon,
                action = () =>
                {
                    Pawn currentOp = FindPhysicalKeyOperator(ap, wearer);
                    if (currentOp == null || !isLocked) return;
                    UnlockAndReturnLock(currentOp, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false);
                }
            };
        }
    }
}
