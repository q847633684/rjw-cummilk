using System;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>单 Def 动态全息锁属性（替代旧的复制 Locked* ThingDef 模式）。</summary>
public class CompProperties_LockableApparel : CompProperties
{
    public bool blocksBreastsWhenLocked;
    public bool blocksPenisWhenLocked;
    public bool blocksVaginaWhenLocked;
    public bool blocksUrethraWhenLocked;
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
    public bool defaultHasLockHardware;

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
public class Comp_LockableApparel : ThingComp
{
    bool hasLockHardware;
    bool isLocked;
    string lockName;
    string lockKey;
    Pawn lockProducer;

    public CompProperties_LockableApparel LockProps => (CompProperties_LockableApparel)props;
    public bool HasLockHardware => hasLockHardware;
    public bool IsLocked => isLocked;
    public string LockName => lockName;
    public string LockKey => lockKey;
    public Pawn LockProducer => lockProducer;

    public void SetHasLockHardware(bool value)
    {
        hasLockHardware = value;
    }

    public override void PostPostMake()
    {
        base.PostPostMake();
        if (RjwBondageHelper.Active && LockProps.defaultHasLockHardware)
            hasLockHardware = true;
    }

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
        Scribe_Values.Look(ref hasLockHardware, "BodyFluid.LockHasHardware", LockProps.defaultHasLockHardware);
        Scribe_Values.Look(ref isLocked, "BodyFluid.LockIsLocked", false);
        Scribe_Values.Look(ref lockName, "BodyFluid.LockName");
        Scribe_Values.Look(ref lockKey, "BodyFluid.LockKey");
        Scribe_References.Look(ref lockProducer, "BodyFluid.LockProducer", saveDestroyedThings: true);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && isLocked)
            hasLockHardware = true;
    }

    public override bool AllowStackWith(Thing t)
    {
        if (isLocked || hasLockHardware) return false;
        Comp_LockableApparel other = t?.TryGetComp<Comp_LockableApparel>();
        if (other != null && (other.IsLocked || other.HasLockHardware)) return false;
        return base.AllowStackWith(t);
    }

    public override string TransformLabel(string label)
    {
        if (isLocked && !lockName.NullOrEmpty())
            return label + " \"" + lockName + "\"";
        if (hasLockHardware)
            return label + " (" + "BodyFluid.Lock.HardwareTag".Translate() + ")";
        return label;
    }

    public override string CompInspectStringExtra()
    {
        string resLine = (parent as Apparel)?.Wearer is Pawn wearer
            ? LatexDualResonanceHelper.BuildInspectLine(wearer, parent as Apparel)
            : null;
        if (!isLocked)
        {
            if (hasLockHardware)
            {
                string hwLine = "BodyFluid.Lock.InspectHardwareReady".Translate();
                return resLine != null ? hwLine + "\n" + resLine : hwLine;
            }
            return resLine;
        }
        string engraving = "BodyFluid.Lock.InspectEngraving".Translate(lockName ?? "?");
        string keyText = "BodyFluid.Lock.InspectKey".Translate(lockKey ?? "?");
        string baseText = lockProducer != null
            ? engraving + "\n" + keyText + "\n" + "BodyFluid.ItemProducer".Translate(lockProducer.LabelShort)
            : engraving + "\n" + keyText;
        return resLine != null ? baseText + "\n" + resLine : baseText;
    }

    /// <summary>RJW 式他人穿衣自动落锁：生成 32 位随机密钥与 1 枚实体 Holokey 交给穿衣者，默认锁定全部纳米衣子锁。</summary>
    public bool EngageLockOnForcedWear(Pawn actor)
    {
        if (!RjwBondageHelper.Active || !hasLockHardware || isLocked) return false;

        string newKey = GenerateHexKey32();
        string newName = GenerateEngravedName(newKey);
        Pawn producer = parent.TryGetComp<Comp_ShowProducer>()?.producer;

        isLocked = true;
        lockName = newName;
        lockKey = newKey;
        lockProducer = producer;

        Comp_NanoBodysuit nano = parent.TryGetComp<Comp_NanoBodysuit>();
        nano?.LockAllSupportedParts();

        Thing holokey = RjwBondageHelper.CreateStampedHolokey(lockName, lockKey, lockProducer);
        if (holokey != null && !RjwBondageHelper.GiveThingToPawnOrDrop(holokey, actor, parent))
        {
            // 无法安置唯一钥匙时回滚落锁，避免无钥软锁。
            holokey.Destroy();
            isLocked = false;
            lockName = null;
            lockKey = null;
            lockProducer = null;
            nano?.UnlockAllParts();
            BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
            return false;
        }

        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
        Messages.Message("BodyFluid.Lock.LockedWithKey".Translate(parent.LabelCap, lockName),
            actor ?? parent, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    /// <summary>解锁并脱下（RJW 式）：销毁配对钥匙、清除落锁与子锁、保留锁芯，不退还散装 Hololock。</summary>
    public bool UnlockAndRemove(Pawn actor, Thing usedPhysicalKey = null, bool dropApparel = true, bool allowNeuralKey = false)
    {
        if (!RjwBondageHelper.Active || !isLocked) return false;

        string oldKey = lockKey;
        string oldName = lockName;

        if (!RjwBondageHelper.TryConsumeMatchingKey(actor, oldKey, usedPhysicalKey, allowNeuralKey))
            return false;

        ClearLockState();

        if (dropApparel && parent is Apparel ap && ap.Wearer != null)
        {
            ProtectAttachedSterileBag(ap.Wearer, ap);
            DropWornApparel(ap);
        }

        Messages.Message("BodyFluid.Lock.UnlockedRemoved".Translate(parent.LabelCap, oldName ?? "?"),
            actor ?? parent, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    /// <summary>升级继承锁芯与单把全息锁（不重建/消耗唯一密钥）。</summary>
    public void CopyLockFrom(Comp_LockableApparel source)
    {
        if (source == null) return;
        if (source.hasLockHardware || source.IsLocked)
            hasLockHardware = true;
        if (!source.IsLocked) return;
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
                nano.SetFormLocked(srcNano.FormLocked);
            }
            else
            {
                nano.LockAllSupportedParts();
            }
        }
    }

    /// <summary>
    /// 访问清障用的真解锁：清除锁态但保留锁名/密钥/产主，脱下的装备仍是原来那把钥匙的配对；
    /// 不消耗钥匙。失败回滚时用 RelockAfterAccess 原样锁回。
    /// </summary>
    internal void UnlockForAccess()
    {
        if (!isLocked) return;
        isLocked = false;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    /// <summary>访问清障失败回滚：把 UnlockForAccess 清掉的锁态原样锁回。</summary>
    internal void RelockAfterAccess()
    {
        if (isLocked || string.IsNullOrEmpty(lockKey)) return;
        isLocked = true;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
    }

    /// <summary>在身手术原位替换前静默清除旧件锁字段（不退锁不丢件）。</summary>
    internal void ClearLockForReplacement()
    {
        isLocked = false;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
        lockName = null;
        lockKey = null;
        lockProducer = null;
    }

    /// <summary>反软锁手术强拆：清除锁态、破坏锁芯（hasLockHardware = false）并卸下衣物。</summary>
    public void ForceClearLockWithoutRefund(Pawn wearer)
    {
        ClearLockState();
        hasLockHardware = false;
        if (parent is Apparel ap && (wearer == null || ap.Wearer == wearer))
        {
            ProtectAttachedSterileBag(ap.Wearer, ap);
            DropWornApparel(ap);
        }
    }

    /// <summary>伴侣死亡等应急解锁：不消耗钥匙、不脱衣、保留锁芯，解除落锁与全部子锁。</summary>
    public void EmergencyClearLockKeepHardware()
    {
        if (!isLocked) return;
        ClearLockState();
    }

    void ClearLockState()
    {
        isLocked = false;
        BodyFluid.UI.Window_ProducerRestrictions.NotifyStateChanged((parent as Apparel)?.Wearer);
        lockName = null;
        lockKey = null;
        lockProducer = null;

        parent.TryGetComp<Comp_NanoBodysuit>()?.UnlockAllParts();
    }

    static void ProtectAttachedSterileBag(Pawn wearer, Apparel ap)
    {
        if (wearer == null || ap == null) return;
        Comp_Catheter cath = ap.TryGetComp<Comp_Catheter>();
        if (cath?.AttachedBag != null)
        {
            Thing bag = cath.DetachBag();
            if (bag != null) CatheterUtility.MoveBagToWearerInventory(wearer, bag, dropNearIfFull: true);
        }
        Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
        if (nano?.AttachedSterileBag != null)
        {
            Thing bag = nano.DetachSterileBag();
            if (bag != null) CatheterUtility.MoveBagToWearerInventory(wearer, bag, dropNearIfFull: true);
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

}
