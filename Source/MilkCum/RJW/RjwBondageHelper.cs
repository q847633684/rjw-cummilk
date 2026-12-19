using System.Collections.Generic;
using Cumpilation.Cumflation;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// RJW 拘束/Hololock 联动（核验自 rjw 1.6 Source：CompHoloCryptoStamped.key / matches；
/// Genital_Helper.hands_blocked / genitals_blocked；bondage_gear_extensions.has_lock）。
/// 见 记忆库/逻辑.md §12.17。
/// </summary>
public static class RjwBondageHelper
{
    public const int TempUnlockTicks = 100;
    const int LeakCooldownTicks = 2500;

    /// <summary>临时开锁：起始 tick + 开锁发起者；仅同 actor 在窗内可经 CanAccess 放行。</summary>
    static readonly Dictionary<int, (int start, int actorId)> TempUnlockStart = new();
    static readonly Dictionary<int, int> LeakLastTick = new();
    const int TempUnlockWindowTicks = 60000;

    internal static void ClearTransientCaches()
    {
        TempUnlockStart.Clear();
        LeakLastTick.Clear();
    }

    internal static void PruneTransientCaches(int now)
    {
        if (TempUnlockStart.Count > 0)
        {
            List<int> stale = null;
            foreach (var kv in TempUnlockStart)
            {
                int start = kv.Value.start;
                if (now < start || now - start >= TempUnlockWindowTicks)
                {
                    stale ??= new List<int>();
                    stale.Add(kv.Key);
                }
            }
            if (stale != null)
                for (int i = 0; i < stale.Count; i++)
                    TempUnlockStart.Remove(stale[i]);
        }
        EmTransientCache.PruneByLastTick(LeakLastTick, now, LeakCooldownTicks * 4);
    }

    public static bool Active => ModsConfig.IsActive("rim.job.world");

    static ThingDef _hololockDef;
    static ThingDef _holokeyDef;

    public static ThingDef HololockDef
        => _hololockDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hololock");

    public static ThingDef HolokeyDef
        => _holokeyDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Holokey");

    public static bool TryReadPhysicalHolokey(Thing holokey, out string name, out string key)
    {
        name = null;
        key = null;
        if (!Active || holokey == null || holokey.Destroyed) return false;
        if (holokey.def?.defName != "Holokey" || holokey.def is bondage_gear_def) return false;
        CompHoloCryptoStamped ks = holokey.TryGetComp<CompHoloCryptoStamped>();
        if (ks == null || string.IsNullOrEmpty(ks.key)) return false;
        name = ks.name;
        key = ks.key;
        return true;
    }

    public static bool TryReadPhysicalHolokeyProducer(Thing holokey, out Pawn producer)
    {
        producer = null;
        if (!Active || holokey == null || holokey.Destroyed) return false;
        CompShowProducer show = holokey.TryGetComp<CompShowProducer>();
        if (show?.producer == null) return false;
        producer = show.producer;
        return true;
    }

    public static bool ApparelMatchesCryptoKey(Apparel apparel, string key)
    {
        if (!Active || apparel == null || string.IsNullOrEmpty(key)) return false;
        CompHoloCryptoStamped stamp = apparel.TryGetComp<CompHoloCryptoStamped>();
        return stamp != null && string.Equals(stamp.key, key, System.StringComparison.Ordinal);
    }

    public static Thing CreateStampedHolokey(string name, string key, Pawn producer = null)
    {
        if (!Active || string.IsNullOrEmpty(key)) return null;
        ThingDef def = HolokeyDef;
        if (def == null) return null;
        Thing holokey = ThingMaker.MakeThing(def);
        CompHoloCryptoStamped stamp = holokey.TryGetComp<CompHoloCryptoStamped>();
        if (stamp != null)
        {
            stamp.name = name;
            stamp.key = key;
        }
        if (producer != null)
        {
            CompShowProducer show = holokey.TryGetComp<CompShowProducer>();
            if (show != null)
            {
                show.producer = producer;
                show.producerKind = producer.kindDef;
            }
        }
        return holokey;
    }

    public static Thing CreateCleanHololock()
    {
        if (!Active) return null;
        ThingDef def = HololockDef;
        return def != null ? ThingMaker.MakeThing(def) : null;
    }

    public static bool GiveThingToPawnOrDrop(Thing thing, Pawn preferredPawn, Thing fallbackTarget)
    {
        if (thing == null) return false;
        if (preferredPawn?.inventory?.innerContainer != null
            && preferredPawn.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: false))
            return true;

        Map map = preferredPawn?.MapHeld ?? fallbackTarget?.MapHeld;
        IntVec3 pos = preferredPawn?.MapHeld != null
            ? preferredPawn.PositionHeld
            : (fallbackTarget?.PositionHeld ?? IntVec3.Invalid);
        if (map != null && pos.IsValid && GenPlace.TryPlaceThing(thing, pos, map, ThingPlaceMode.Near))
            return true;
        return false;
    }

    public static void RemoveAndDestroyThing(Thing t)
    {
        if (t == null || t.Destroyed) return;
        if (t is Apparel wornApp && t.ParentHolder is Pawn_ApparelTracker apTracker)
            apTracker.Remove(wornApp);
        else if (t.holdingOwner != null)
            t.holdingOwner.Remove(t);
        t.Destroy();
    }

    public static bool TryConsumeNeuralKey(Pawn actor, string key)
        => actor != null && !string.IsNullOrEmpty(key) && NeuralKeyringUtility.GetKeyring(actor)?.TryRemoveKey(key) == true;

    public static Thing FindMatchingPhysicalHolokey(Pawn actor, string key, Apparel exclude = null)
    {
        if (!Active || actor == null || string.IsNullOrEmpty(key)) return null;

        bool Match(Thing t)
        {
            if (t == null || t == exclude) return false;
            return TryReadPhysicalHolokey(t, out _, out string k)
                && string.Equals(k, key, System.StringComparison.Ordinal);
        }

        if (actor.apparel?.WornApparel != null)
        {
            var worn = actor.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
                if (Match(worn[i])) return worn[i];
        }
        if (actor.inventory?.innerContainer != null)
        {
            var inv = actor.inventory.innerContainer;
            for (int i = 0; i < inv.Count; i++)
                if (Match(inv[i])) return inv[i];
        }
        if (actor.carryTracker?.CarriedThing != null && Match(actor.carryTracker.CarriedThing))
            return actor.carryTracker.CarriedThing;
        return null;
    }

    public static bool TryConsumeMatchingKey(Pawn actor, string key, Thing usedPhysicalKey = null, bool allowNeuralKey = true)
    {
        if (!Active || string.IsNullOrEmpty(key)) return false;

        if (usedPhysicalKey != null && !usedPhysicalKey.Destroyed)
        {
            if (!TryReadPhysicalHolokey(usedPhysicalKey, out _, out string pk)
                || !string.Equals(pk, key, System.StringComparison.Ordinal))
                return false;
            RemoveAndDestroyThing(usedPhysicalKey);
            return true;
        }

        if (actor == null) return false;
        if (allowNeuralKey && TryConsumeNeuralKey(actor, key))
            return true;

        Thing physical = FindMatchingPhysicalHolokey(actor, key);
        if (physical == null) return false;
        RemoveAndDestroyThing(physical);
        return true;
    }

    public static bool ApparelBlocksBreasts(Apparel a)
    {
        if (a == null) return false;
        if (a.def is bondage_gear_def bg && bg.blocks_breasts) return true;
        return a.TryGetComp<Comp_LockableApparel>() is { IsLocked: true } lc && lc.LockProps.blocksBreastsWhenLocked;
    }

    public static bool ApparelBlocksPenis(Apparel a)
    {
        if (a == null) return false;
        if (a.def is bondage_gear_def bg && bg.blocks_penis) return true;
        return a.TryGetComp<Comp_LockableApparel>() is { IsLocked: true } lc && lc.LockProps.blocksPenisWhenLocked;
    }

    public static bool ApparelBlocksVagina(Apparel a)
    {
        if (a == null) return false;
        if (a.def is bondage_gear_def bg && bg.blocks_vagina) return true;
        return a.TryGetComp<Comp_LockableApparel>() is { IsLocked: true } lc && lc.LockProps.blocksVaginaWhenLocked;
    }

    public static bool ApparelBlocksGenitals(Apparel a)
        => ApparelBlocksPenis(a) || ApparelBlocksVagina(a);

    public static bool HasMatchingPhysicalHolokey(Pawn actor, Apparel lockedGear)
    {
        if (!Active || actor == null || lockedGear == null) return false;

        string requiredKey;
        Comp_LockableApparel lockComp = lockedGear.TryGetComp<Comp_LockableApparel>();
        if (lockComp != null)
        {
            if (!lockComp.IsLocked) return true;
            requiredKey = lockComp.LockKey;
        }
        else
        {
            var gearStamp = lockedGear.TryGetComp<CompHoloCryptoStamped>();
            if (gearStamp == null) return !lockedGear.has_lock();
            requiredKey = gearStamp.key;
        }

        if (string.IsNullOrEmpty(requiredKey)) return false;
        return FindMatchingPhysicalHolokey(actor, requiredKey, lockedGear) != null;
    }

    public static bool HasMatchingHolokey(Pawn actor, Apparel lockedGear)
    {
        if (!Active || actor == null || lockedGear == null) return false;

        string requiredKey;
        Comp_LockableApparel lockComp = lockedGear.TryGetComp<Comp_LockableApparel>();
        if (lockComp != null)
        {
            if (!lockComp.IsLocked) return true;
            requiredKey = lockComp.LockKey;
        }
        else
        {
            var gearStamp = lockedGear.TryGetComp<CompHoloCryptoStamped>();
            if (gearStamp == null) return !lockedGear.has_lock();
            requiredKey = gearStamp.key;
        }

        if (string.IsNullOrEmpty(requiredKey)) return false;

        if (NeuralKeyringUtility.HasKey(actor, requiredKey))
            return true;

        return FindMatchingPhysicalHolokey(actor, requiredKey, lockedGear) != null;
    }

    public static bool WearingArmbinder(Pawn p)
    {
        if (!Active || p == null) return false;
        try { return Genital_Helper.hands_blocked(p); }
        catch { return false; }
    }

    /// <summary>
    /// 阴道封堵：RJW blocks_vagina（含关着的带锁吸阴泵；不含仅 blocks_penis 的带锁吸精泵）。
    /// 泄精 / 漏精 / 抽精手术等阴道侧逻辑应使用此方法，避免扶她戴关闭的带锁吸精泵被误拦。
    /// </summary>
    public static bool WearingVaginaChastity(Pawn p)
    {
        if (!Active || p?.apparel?.WornApparel == null) return false;
        Apparel selfPump = GetWornLockedGenitalPump(p);
        if (selfPump != null && !IsTemporarilyUnlockedAny(selfPump)
            && ApparelBlocksVagina(selfPump))
        {
            Comp_PortableGenitalPumpBase comp = selfPump.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (comp != null && !comp.AutoPump) return true;
        }
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (a == selfPump) continue;
            if (!ApparelBlocksVagina(a)) continue;
            if (IsTemporarilyUnlockedAny(a)) continue;
            return true;
        }
        return false;
    }

    /// <summary>
    /// 生殖器封堵：RJW blocks_penis/vagina，或带锁吸精/吸阴泵关着。
    /// 带锁泵开着时自身不算封精（泵在抽）；其它贞操件仍算。
    /// </summary>
    public static bool WearingGenitalChastity(Pawn p)
    {
        if (!Active || p == null) return false;
        if (IsLockedGenitalPumpSealed(p)) return true;
        if (IsOtherGenitalChastityBlocking(p)) return true;
        return false;
    }

    /// <summary>除带锁吸精/吸阴泵外，是否还有挡生殖器的锁具（本泵封精只走 IsLockedGenitalPumpSealed；临时开锁中的跳过）。</summary>
    public static bool IsOtherGenitalChastityBlocking(Pawn p)
    {
        if (!Active || p?.apparel?.WornApparel == null) return false;
        Apparel selfPump = GetWornLockedGenitalPump(p);
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (a == selfPump) continue;
            if (!ApparelBlocksGenitals(a)) continue;
            if (IsTemporarilyUnlockedAny(a)) continue;
            return true;
        }
        return false;
    }

    public static Apparel GetWornLockedGenitalPump(Pawn p)
        => Active ? Comp_PortableGenitalPumpBase.GetWornGenitalPump(p, lockedOnly: true) : null;

    /// <summary>带锁吸精/吸阴泵关着 = 与贞操带同级封堵（持钥可 Job 内临时开锁，或开泵）。</summary>
    public static bool IsLockedGenitalPumpSealed(Pawn wearer)
    {
        Apparel pump = GetWornLockedGenitalPump(wearer);
        if (pump == null) return false;
        if (IsTemporarilyUnlockedAny(pump)) return false;
        Comp_PortableGenitalPumpBase comp = pump.TryGetComp<Comp_PortableGenitalPumpBase>();
        return comp != null && !comp.AutoPump;
    }

    /// <summary>仍封精、持钥但本 actor 尚未临时开锁的件（关着的吸精/吸阴泵 + 其它挡精 bondage）。</summary>
    public static void CollectGenitalSealsNeedingUnlock(Pawn actor, Pawn wearer, List<Apparel> dst)
    {
        if (dst == null || actor == null || wearer == null || !Active) return;
        Apparel pump = GetWornLockedGenitalPump(wearer);
        if (pump != null)
        {
            Comp_PortableGenitalPumpBase comp = pump.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (comp != null && !comp.AutoPump && !IsTemporarilyUnlockedAny(pump)
                && !IsTemporarilyUnlocked(pump, actor) && HasMatchingHolokey(actor, pump))
                dst.Add(pump);
        }
        if (wearer.apparel?.WornApparel == null) return;
        for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
        {
            Apparel a = wearer.apparel.WornApparel[i];
            if (a == null || a == pump) continue;
            if (!ApparelBlocksGenitals(a)) continue;
            if (IsTemporarilyUnlockedAny(a)) continue;
            if (IsTemporarilyUnlocked(a, actor)) continue;
            if (!HasMatchingHolokey(actor, a)) continue;
            dst.Add(a);
        }
    }

    /// <summary>actor 是否持有解开 wearer 当前全部封精件所需的钥匙。</summary>
    public static bool CanUnlockAllGenitalSeals(Pawn actor, Pawn wearer)
    {
        if (!WearingGenitalChastity(wearer)) return true;
        if (actor == null) return false;
        Apparel pump = GetWornLockedGenitalPump(wearer);
        if (pump != null)
        {
            Comp_PortableGenitalPumpBase comp = pump.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (comp != null && !comp.AutoPump && !IsTemporarilyUnlockedAny(pump)
                && !HasMatchingHolokey(actor, pump))
                return false;
        }
        if (wearer.apparel?.WornApparel == null) return true;
        for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
        {
            Apparel a = wearer.apparel.WornApparel[i];
            if (a == null || a == pump) continue;
            if (!ApparelBlocksGenitals(a)) continue;
            if (IsTemporarilyUnlockedAny(a)) continue;
            if (!HasMatchingHolokey(actor, a)) return false;
        }
        return true;
    }

    /// <summary>封精件是否均可被 Holokey 管理（账单可见用）。</summary>
    public static bool AllGenitalSealsHolokeyManaged(Pawn wearer)
    {
        if (!WearingGenitalChastity(wearer)) return true;
        Apparel pump = GetWornLockedGenitalPump(wearer);
        if (pump != null)
        {
            Comp_PortableGenitalPumpBase comp = pump.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (comp != null && !comp.AutoPump && !IsTemporarilyUnlockedAny(pump)
                && !IsLockHolokeyManaged(pump))
                return false;
        }
        if (wearer.apparel?.WornApparel == null) return true;
        for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
        {
            Apparel a = wearer.apparel.WornApparel[i];
            if (a == null || a == pump) continue;
            if (!ApparelBlocksGenitals(a)) continue;
            if (IsTemporarilyUnlockedAny(a)) continue;
            if (!IsLockHolokeyManaged(a))
                return false;
        }
        return true;
    }

    static bool IsLockHolokeyManaged(Apparel a)
    {
        if (a == null || !a.has_lock()) return true;
        if (a.TryGetComp<Comp_LockableApparel>() is { IsLocked: true } lc)
            return !string.IsNullOrEmpty(lc.LockKey);
        return a.TryGetComp<CompHoloCryptoStamped>() != null;
    }

    public static Apparel GetWornLockedPortablePump(Pawn p)
    {
        if (!Active || p?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < p.apparel.WornApparel.Count; i++)
        {
            Apparel a = p.apparel.WornApparel[i];
            if (a?.def == null) continue;
            if (a.def == MilkCumDefOf.MilkCum_PortableBreastPump && Comp_LockableApparel.IsLockedApparel(a))
                return a;
        }
        return null;
    }

    /// <summary>带锁吸奶泵关着 = 胸部全局密封。</summary>
    public static bool IsLockedPumpSealed(Pawn wearer)
    {
        Apparel pump = GetWornLockedPortablePump(wearer);
        if (pump == null) return false;
        if (IsTemporarilyUnlockedAny(pump)) return false;
        Comp_PortableBreastPump comp = pump.TryGetComp<Comp_PortableBreastPump>();
        return comp != null && !comp.AutoPump;
    }

    /// <summary>胸部密封：带锁泵关着。扣池 / 自手挤 / 渗漏 / 闷渗用。API 名保留。</summary>
    public static bool IsBreastChastityLocked(Pawn wearer)
        => IsLockedPumpSealed(wearer);

    /// <summary>多重拘束：手/生殖器被挡，或穿 ≥2 件带锁拘束（全面榨取梯度）。</summary>
    public static bool IsHeavilyRestrained(Pawn pawn)
    {
        if (pawn == null) return false;
        int locks = 0;
        if (IsLockedPumpSealed(pawn)) locks++;
        try
        {
            if (Genital_Helper.hands_blocked(pawn)) locks++;
            if (Genital_Helper.genitals_blocked(pawn)) locks++;
        }
        catch
        {
            // RJW API 变动时 no-op
        }
        if (pawn.apparel?.WornApparel != null)
        {
            var worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel a = worn[i];
                if (a == null) continue;
                if ((a.def is bondage_gear_def && a.has_lock()) || Comp_LockableApparel.IsLockedApparel(a))
                    locks++;
            }
        }
        return locks >= 2;
    }

    /// <summary>actor 对单件锁具是否过密封门（临时开锁或持配对钥匙）。</summary>
    static bool PassesSealGate(Apparel gear, Pawn actor)
    {
        if (gear == null) return true;
        if (IsTemporarilyUnlocked(gear, actor)) return true;
        return actor != null && HasMatchingHolokey(actor, gear);
    }

    /// <summary>是否存在仍有效的临时开锁（物理开锁窗，不看 actor）。</summary>
    public static bool IsTemporarilyUnlockedAny(Apparel gear)
    {
        if (gear == null) return false;
        int id = gear.thingIDNumber;
        int now = Find.TickManager.TicksGame;
        if (!TempUnlockStart.TryGetValue(id, out var entry)) return false;
        if (now >= entry.start && now - entry.start < TempUnlockWindowTicks)
            return true;
        TempUnlockStart.Remove(id);
        return false;
    }

    /// <summary>仅开锁发起者在时间窗内视为可经权限放行。</summary>
    public static bool IsTemporarilyUnlocked(Apparel gear, Pawn actor)
    {
        if (gear == null || actor == null) return false;
        int id = gear.thingIDNumber;
        int now = Find.TickManager.TicksGame;
        if (!TempUnlockStart.TryGetValue(id, out var entry)) return false;
        if (now < entry.start || now - entry.start >= TempUnlockWindowTicks)
        {
            TempUnlockStart.Remove(id);
            return false;
        }
        return entry.actorId == actor.thingIDNumber;
    }

    public static void BeginTemporaryUnlock(Apparel gear, Pawn actor)
    {
        if (gear == null || actor == null) return;
        TempUnlockStart[gear.thingIDNumber] = (Find.TickManager.TicksGame, actor.thingIDNumber);
    }

    public static void EndTemporaryUnlock(Apparel gear)
    {
        if (gear == null) return;
        TempUnlockStart.Remove(gear.thingIDNumber);
    }

    /// <summary>actor 能否接触 wearer 的胸部（挤奶/吸奶）。自手挤另见 AllowSelfHand。见 记忆库/逻辑.md §12.17。</summary>
    public static bool CanAccessBreasts(Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        Apparel pump = GetWornLockedPortablePump(wearer);
        if (pump != null)
        {
            Comp_PortableBreastPump comp = pump.TryGetComp<Comp_PortableBreastPump>();
            if (comp != null && !comp.AutoPump && !PassesSealGate(pump, actor))
            {
                failKey = "MilkCum.FailBreastChastityLocked";
                return false;
            }
        }
        return true;
    }

    /// <summary>仍密封、持钥但本 actor 尚未临时开锁的关着的带锁泵。</summary>
    public static void CollectSealsNeedingUnlock(Pawn actor, Pawn wearer, List<Apparel> dst)
    {
        if (dst == null || actor == null || wearer == null) return;
        Apparel pump = GetWornLockedPortablePump(wearer);
        if (pump == null) return;
        Comp_PortableBreastPump comp = pump.TryGetComp<Comp_PortableBreastPump>();
        if (comp != null && !comp.AutoPump && !IsTemporarilyUnlockedAny(pump)
            && !IsTemporarilyUnlocked(pump, actor) && HasMatchingHolokey(actor, pump))
            dst.Add(pump);
    }

    public static void TryGiveKeyholderRelief(Pawn keyholder, Pawn locked)
    {
        if (keyholder == null || locked == null || MilkCumDefOf.MilkCum_KeyholderExclusiveRelief == null) return;
        if (keyholder.needs?.mood?.thoughts?.memories == null) return;
        // 按当前 Job 精准跳过：强挤/强吸不发安抚；护理、亲喂、精侧开锁不受影响
        if (keyholder != locked)
        {
            JobDef cur = keyholder.CurJobDef;
            if (cur == JobDefOf.Milk && !MilkPermissionExtensions.IsAllowedAnyMilker(locked, keyholder))
                return;
            if (cur == MilkCumDefOf.MilkCum_ActiveSuckle && !MilkPermissionExtensions.IsAllowedSuckler(locked, keyholder))
                return;
        }
        bool bond = keyholder.IsLovePartnerOf(locked);
        if (!bond && MilkCumDefOf.MilkCum_ExclusiveNursingBond != null)
        {
            var mems = locked.needs?.mood?.thoughts?.memories?.Memories;
            if (mems != null)
            {
                for (int i = 0; i < mems.Count; i++)
                {
                    Thought_Memory m = mems[i];
                    if (m?.def == MilkCumDefOf.MilkCum_ExclusiveNursingBond && m.otherPawn == keyholder)
                    {
                        bond = true;
                        break;
                    }
                }
            }
        }
        if (!bond) return;
        keyholder.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_KeyholderExclusiveRelief, locked);
        locked.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_KeyholderExclusiveRelief, keyholder);
    }

    /// <summary>贞操带脱下后集中排出部分 Cumflation。</summary>
    public static void OnApparelRemoved(Pawn pawn, Apparel apparel)
    {
        if (!Active || pawn == null || apparel == null) return;
        EndTemporaryUnlock(apparel);
        if (!ApparelBlocksGenitals(apparel)) return;

        Hediff cumflation = null;
        try { cumflation = CumflationUtility.TryGetCumflationHediff(pawn); }
        catch { /* RJW/Cumpilation 未就绪 */ }
        if (cumflation == null || cumflation.Severity < 0.05f) return;

        float drop = Mathf.Min(cumflation.Severity, 0.2f + cumflation.Severity * 0.25f);
        // BUG-10：排空后低于 0.05 时移除膨胀 Hediff，不留 0 严重度残留。
        float newSeverity = cumflation.Severity - drop;
        if (newSeverity < 0.05f)
            pawn.health?.RemoveHediff(cumflation);
        else
            cumflation.Severity = Mathf.Max(0f, newSeverity);
        if (pawn.MapHeld == null) return;
        ThingDef filth = DefDatabase<ThingDef>.GetNamedSilentFail("FilthCum")
            ?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Cum")
            ?? ThingDefOf.Filth_Vomit;
        if (filth != null)
            FilthMaker.TryMakeFilth(pawn.PositionHeld, pawn.MapHeld, filth, Mathf.Clamp(Mathf.CeilToInt(drop * 4f), 1, 3));
    }

    /// <summary>高压渗漏：贞操带胀腹或胸部罩满池。</summary>
    public static void TickLockedLeak(Pawn pawn)
    {
        if (!Active || pawn?.Map == null || !pawn.Spawned) return;
        int now = Find.TickManager.TicksGame;
        int id = pawn.thingIDNumber;
        if (LeakLastTick.TryGetValue(id, out int last)
            && now >= last && now - last < LeakCooldownTicks)
            return;

        bool chastityHigh = false;
        if (WearingGenitalChastity(pawn))
        {
            Hediff cf = null;
            try { cf = CumflationUtility.TryGetCumflationHediff(pawn); } catch { /* ignore */ }
            chastityHigh = cf != null && cf.Severity >= 0.95f;
        }

        bool sealHigh = false;
        if (IsBreastChastityLocked(pawn))
        {
            var milk = pawn.CompMilkCumMilkable();
            sealHigh = milk != null && milk.Fullness >= milk.maxFullness * 0.95f;
        }

        if (!chastityHigh && !sealHigh) return;
        if (sealHigh && MilkCum.Milk.Helpers.MilkBreastContainmentHelper.BlocksExternalMilkSpill(pawn))
            sealHigh = false;
        if (!chastityHigh && !sealHigh) return;
        if (!Rand.Chance(0.15f)) return;

        LeakLastTick[id] = now;
        ThingDef filthDef = sealHigh
            ? (MilkCumDefOf.MilkCum_HumanMilkFilth ?? DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_HumanMilkFilth"))
            : (DefDatabase<ThingDef>.GetNamedSilentFail("FilthCum")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Cum")
                ?? ThingDefOf.Filth_Vomit);
        if (filthDef != null)
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, filthDef, 1);

        var excludes = new List<Pawn> { pawn };
        if (LeakCum_PrivacyUtil.CanSeeDeflateSpot(excludes, pawn.Position, pawn.Map, out _)
            && !LactationSocialHelper.ExemptsLivestockShame(pawn)
            && MilkCumDefOf.MilkCum_LockedLeakPublicShame != null)
        {
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_LockedLeakPublicShame);
        }
    }

    /// <summary>胸部罩锁定时轻度抬炎症/乳腺炎风险倍率。</summary>
    public static float LockedBraRiskMult(Pawn p)
        => IsBreastChastityLocked(p) ? 1.25f : 1f;

    public static bool ForcesLivestockThought(Pawn p)
        => GetWornLockedPortablePump(p) != null;
}
