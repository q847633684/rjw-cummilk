using System;
using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>单枚脑内加密密钥条目（与 RJW CompHoloCryptoStamped 32 位大写十六进制格式兼容）。</summary>
public class NeuralKeyEntry : IExposable
{
    public string name;
    public string key;
    public string itemLabel;
    public Pawn producer;

    public NeuralKeyEntry() { }

    public NeuralKeyEntry(string name, string key, string itemLabel, Pawn producer = null)
    {
        this.name = name;
        this.key = key;
        this.itemLabel = itemLabel;
        this.producer = producer;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref name, "name");
        Scribe_Values.Look(ref key, "key");
        Scribe_Values.Look(ref itemLabel, "itemLabel");
        Scribe_References.Look(ref producer, "producer", saveDestroyedThings: true);
    }
}

public class HediffCompProperties_NeuralKeyring : HediffCompProperties
{
    public HediffCompProperties_NeuralKeyring()
    {
        compClass = typeof(HediffComp_NeuralKeyring);
    }
}

/// <summary>
/// 脑部神经密钥环 Hediff 组件：仅通过手术将实体 Holokey 植入脑部写入。
/// 脑内密钥仅授予日常控制权限（开关泵、纳米衣形态、临时开锁）；不可导出、不可直接脱衣解锁。
/// 当最后一枚密钥被移除（如双人神经解绑）时自动清除本 Hediff。
/// </summary>
public class HediffComp_NeuralKeyring : HediffComp
{
    List<NeuralKeyEntry> keys = new();

    public IReadOnlyList<NeuralKeyEntry> Keys => keys;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Collections.Look(ref keys, "BodyFluid.NeuralKeys", LookMode.Deep);
        keys ??= new List<NeuralKeyEntry>();
    }

    public bool HasKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        for (int i = 0; i < keys.Count; i++)
        {
            if (string.Equals(keys[i]?.key, key, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public bool AddKey(string name, string key, string itemLabel, Pawn producer = null)
    {
        if (string.IsNullOrEmpty(key) || HasKey(key)) return false;
        keys.Add(new NeuralKeyEntry(name, key, itemLabel, producer));
        return true;
    }

    public bool TryTakeKey(string key, out NeuralKeyEntry removed)
    {
        removed = null;
        if (string.IsNullOrEmpty(key)) return false;
        for (int i = 0; i < keys.Count; i++)
        {
            if (string.Equals(keys[i]?.key, key, StringComparison.Ordinal))
            {
                removed = keys[i];
                keys.RemoveAt(i);
                RemoveHediffIfEmpty();
                return true;
            }
        }
        return false;
    }

    public bool TryRemoveKey(string key) => TryTakeKey(key, out _);

    public void UpdateKeyItemLabel(string key, string newItemLabel)
    {
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(newItemLabel)) return;
        for (int i = 0; i < keys.Count; i++)
        {
            if (string.Equals(keys[i]?.key, key, StringComparison.Ordinal))
            {
                keys[i].itemLabel = newItemLabel;
                return;
            }
        }
    }

    void RemoveHediffIfEmpty()
    {
        if (keys.Count > 0) return;
        Pawn p = Pawn;
        if (p?.health?.hediffSet == null || parent == null) return;
        if (p.health.hediffSet.hediffs.Contains(parent))
            p.health.RemoveHediff(parent);
    }

    public override string CompTipStringExtra
    {
        get
        {
            var sb = new StringBuilder();
            sb.Append("BodyFluid.NeuralKeyring.InspectCount".Translate(keys.Count));
            for (int i = 0; i < keys.Count; i++)
            {
                sb.AppendLine();
                sb.Append("  - ").Append(FormatEntry(keys[i]));
            }
            return sb.ToString();
        }
    }

    static string FormatEntry(NeuralKeyEntry entry)
    {
        if (entry == null) return "?";
        string name = entry.name ?? "?";
        string item = entry.itemLabel ?? "?";
        if (entry.producer != null)
            return "BodyFluid.NeuralKeyring.EntryWithProducer".Translate(name, item, entry.producer.LabelShort);
        return "BodyFluid.NeuralKeyring.Entry".Translate(name, item);
    }
}

[StaticConstructorOnStartup]
public static class NeuralKeyringUtility
{
    static HediffDef _keyringDef;
    static bool _keyringDefResolved;
    static HediffDef _rejectionDef;
    static bool _rejectionDefResolved;

    public static HediffDef KeyringDef()
    {
        if (!_keyringDefResolved)
        {
            _keyringDef = BodyFluidDefOf.BodyFluid_NeuralKeyring
                ?? DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_NeuralKeyring");
            _keyringDefResolved = true;
        }
        return _keyringDef;
    }

    public static HediffDef RejectionDef()
    {
        if (!_rejectionDefResolved)
        {
            _rejectionDef = BodyFluidDefOf.BodyFluid_NeuralKeyRejection
                ?? DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_NeuralKeyRejection");
            _rejectionDefResolved = true;
        }
        return _rejectionDef;
    }

    public static HediffWithComps GetKeyringHediff(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return null;
        HediffDef def = KeyringDef();
        if (def == null) return null;
        return pawn.health.hediffSet.GetFirstHediffOfDef(def) as HediffWithComps;
    }

    public static HediffComp_NeuralKeyring GetKeyring(Pawn pawn)
        => GetKeyringHediff(pawn)?.TryGetComp<HediffComp_NeuralKeyring>();

    public static HediffComp_NeuralKeyring GetOrAddKeyring(Pawn pawn, BodyPartRecord brainPart = null)
    {
        HediffComp_NeuralKeyring existing = GetKeyring(pawn);
        if (existing != null) return existing;
        HediffDef def = KeyringDef();
        if (def == null || pawn?.health?.hediffSet == null) return null;
        BodyPartRecord part = brainPart ?? pawn.health.hediffSet.GetBrain();
        if (part == null) return null;
        return (pawn.health.AddHediff(def, part) as HediffWithComps)?.TryGetComp<HediffComp_NeuralKeyring>();
    }

    public static bool HasKey(Pawn pawn, string key) => GetKeyring(pawn)?.HasKey(key) == true;

    static bool ScanPawnsForKey(System.Collections.Generic.IReadOnlyList<Pawn> pawns, string key, out Pawn found)
    {
        found = null;
        if (pawns == null) return false;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn p = pawns[i];
            if (p == null || p.Dead || p.Destroyed) continue;
            if (!HasKey(p, key)) continue;
            found = p;
            return true;
        }
        return false;
    }

    static bool ScanPawnGearForLock(System.Collections.Generic.IReadOnlyList<Pawn> pawns, string key, out Apparel found, out Pawn lockProducer)
    {
        found = null;
        lockProducer = null;
        if (pawns == null) return false;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn p = pawns[i];
            if (CheckApparelList(p?.apparel?.WornApparel, key, out found, out lockProducer))
                return true;
            if (CheckThingContainer(p?.inventory?.innerContainer, key, out found, out lockProducer))
                return true;
            if (CheckSingleThing(p?.carryTracker?.CarriedThing, key, out found, out lockProducer))
                return true;
        }
        return false;
    }

    public static Pawn FindLiveKeyHolderOnMap(Map map, string key)
    {
        if (map?.mapPawns == null || string.IsNullOrEmpty(key)) return null;
        if (ScanPawnsForKey(map.mapPawns.FreeColonistsSpawned, key, out Pawn found)) return found;
        if (ScanPawnsForKey(map.mapPawns.PrisonersOfColonySpawned, key, out found)) return found;
        if (ScanPawnsForKey(map.mapPawns.SlavesOfColonySpawned, key, out found)) return found;
        return null;
    }

    public static bool TryFindMatchingLockableApparel(Map map, string key, out Apparel found, out Pawn lockProducer)
    {
        found = null;
        lockProducer = null;
        if (map == null || string.IsNullOrEmpty(key)) return false;

        if (map.mapPawns != null)
        {
            if (ScanPawnGearForLock(map.mapPawns.FreeColonistsSpawned, key, out found, out lockProducer)) return true;
            if (ScanPawnGearForLock(map.mapPawns.PrisonersOfColonySpawned, key, out found, out lockProducer)) return true;
            if (ScanPawnGearForLock(map.mapPawns.SlavesOfColonySpawned, key, out found, out lockProducer)) return true;
        }

        if (map.listerThings != null)
        {
            var corpses = map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse);
            for (int i = 0; i < corpses.Count; i++)
            {
                Pawn inner = (corpses[i] as Corpse)?.InnerPawn;
                if (CheckApparelList(inner?.apparel?.WornApparel, key, out found, out lockProducer))
                    return true;
                if (CheckThingContainer(inner?.inventory?.innerContainer, key, out found, out lockProducer))
                    return true;
            }

            var groundApp = map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel);
            for (int i = 0; i < groundApp.Count; i++)
            {
                if (CheckSingleThing(groundApp[i], key, out found, out lockProducer))
                    return true;
            }
        }

        return false;
    }

    static bool CheckApparelList(List<Apparel> list, string key, out Apparel found, out Pawn producer)
    {
        found = null;
        producer = null;
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (CheckSingleThing(list[i], key, out found, out producer))
                return true;
        }
        return false;
    }

    static bool CheckThingContainer(ThingOwner container, string key, out Apparel found, out Pawn producer)
    {
        found = null;
        producer = null;
        if (container == null) return false;
        for (int i = 0; i < container.Count; i++)
        {
            if (CheckSingleThing(container[i], key, out found, out producer))
                return true;
        }
        return false;
    }

    static bool CheckSingleThing(Thing thing, string key, out Apparel found, out Pawn producer)
    {
        found = null;
        producer = null;
        if (thing is not Apparel ap) return false;
        Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
        if (lockComp == null || !lockComp.IsLocked) return false;
        if (!string.Equals(lockComp.LockKey, key, StringComparison.Ordinal)) return false;
        found = ap;
        producer = lockComp.LockProducer;
        return true;
    }

    public static void RespawnHolokey(string name, string key, Pawn producer, IntVec3 pos, Map map)
    {
        if (string.IsNullOrEmpty(key) || map == null || !pos.IsValid) return;
        Thing holokey = RjwBondageHelper.CreateStampedHolokey(name, key, producer);
        if (holokey != null)
            GenPlace.TryPlaceThing(holokey, pos, map, ThingPlaceMode.Near);
    }
}

/// <summary>直接手术植入实体 Holokey 至脑部：非产主触发永久排异休眠并退回实体钥匙，产主或无产主写入神经密钥环。</summary>
public class Recipe_ImplantHolokeyInBrain : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (!RjwBondageHelper.Active) return false;
        if (thing is not Pawn pawn || pawn.Dead || pawn.health?.hediffSet == null) return false;
        if (pawn.health.hediffSet.GetBrain() == null) return false;
        HediffDef rejection = BodyFluidDefOf.BodyFluid_NeuralKeyRejection;
        if (rejection != null && pawn.health.hediffSet.HasHediff(rejection)) return false;
        return true;
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (!RjwBondageHelper.Active || pawn == null) return;

        string keyName = null;
        string keyValue = null;
        Pawn producer = null;
        string itemLabel = null;

        if (ingredients != null)
        {
            for (int i = 0; i < ingredients.Count; i++)
            {
                Thing ing = ingredients[i];
                if (ing?.def?.defName != "Holokey") continue;
                if (RjwBondageHelper.TryReadPhysicalHolokey(ing, out keyName, out keyValue))
                {
                    RjwBondageHelper.TryReadPhysicalHolokeyProducer(ing, out producer);
                    itemLabel = ing.def.label;
                    break;
                }
            }
        }

        if (string.IsNullOrEmpty(keyValue)) return;

        Map map = pawn.MapHeld ?? billDoer?.MapHeld;
        IntVec3 dropPos = pawn.MapHeld != null ? pawn.PositionHeld : (billDoer?.PositionHeld ?? IntVec3.Invalid);

        if (NeuralKeyringUtility.TryFindMatchingLockableApparel(map, keyValue, out Apparel matchedApp, out Pawn lockProducer))
        {
            if (producer == null && lockProducer != null)
                producer = lockProducer;
            if (matchedApp?.def != null)
                itemLabel = matchedApp.def.label;
        }

        if (!pawn.Dead && billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
        {
            NeuralKeyringUtility.RespawnHolokey(keyName, keyValue, producer, dropPos, map);
            Messages.Message("BodyFluid.NeuralKeyring.ImplantFailedRefund".Translate(pawn.LabelShort, keyName ?? "?"),
                pawn, MessageTypeDefOf.NegativeEvent, false);
            return;
        }

        if (NeuralKeyringUtility.HasKey(pawn, keyValue))
        {
            NeuralKeyringUtility.RespawnHolokey(keyName, keyValue, producer, dropPos, map);
            Messages.Message("BodyFluid.NeuralKeyring.DuplicateKey".Translate(keyName ?? "?"),
                pawn, MessageTypeDefOf.RejectInput, false);
            return;
        }

        BodyPartRecord brainPart = part ?? pawn.health?.hediffSet?.GetBrain();

        if (producer != null && pawn != producer)
        {
            HediffDef rejectionDef = NeuralKeyringUtility.RejectionDef();
            if (rejectionDef != null && pawn.health?.hediffSet != null && !pawn.health.hediffSet.HasHediff(rejectionDef))
                pawn.health.AddHediff(rejectionDef, brainPart);

            NeuralKeyringUtility.RespawnHolokey(keyName, keyValue, producer, dropPos, map);

            Find.LetterStack?.ReceiveLetter(
                "BodyFluid.NeuralKeyring.RejectionLetterLabel".Translate(pawn.LabelShort),
                "BodyFluid.NeuralKeyring.RejectionLetterText".Translate(pawn.LabelShort, producer.LabelShort, keyName ?? "?"),
                LetterDefOf.NegativeEvent,
                pawn);
            return;
        }

        HediffComp_NeuralKeyring keyring = NeuralKeyringUtility.GetOrAddKeyring(pawn, brainPart);
        if (keyring == null || !keyring.AddKey(keyName, keyValue, itemLabel ?? "Holokey", producer))
        {
            NeuralKeyringUtility.RespawnHolokey(keyName, keyValue, producer, dropPos, map);
            return;
        }

        Messages.Message("BodyFluid.NeuralKeyring.Implanted".Translate(pawn.LabelShort, keyName ?? "?"),
            pawn, MessageTypeDefOf.SilentInput, false);
    }
}

/// <summary>唤醒手术：移除因非产主全息钥匙排异引起的永久休眠 Hediff。</summary>
public class Recipe_ReviveNeuralRejection : Recipe_Surgery
{
    public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
    {
        if (pawn?.health?.hediffSet == null || recipe?.removesHediff == null) yield break;
        var hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.def == recipe.removesHediff && h.Part != null)
                yield return h.Part;
        }
    }

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.health?.hediffSet == null) return false;
        HediffDef def = NeuralKeyringUtility.RejectionDef();
        return def != null && pawn.health.hediffSet.HasHediff(def);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn?.health?.hediffSet == null) return;
        HediffDef def = NeuralKeyringUtility.RejectionDef();
        if (def == null) return;
        Hediff rejection = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (rejection == null) return;

        if (!pawn.Dead && billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
            return;

        pawn.health.RemoveHediff(rejection);
        Messages.Message("BodyFluid.NeuralKeyring.Revived".Translate(pawn.LabelShort),
            pawn, MessageTypeDefOf.PositiveEvent, false);
    }
}

/// <summary>反软锁手术：高难度强拆锁具，销毁 Hololock（不退还）并伴随轻微灼伤风险。</summary>
public class Recipe_ForceRemoveLockedApparel : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.apparel?.WornApparel == null) return false;
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            if (Comp_LockableApparel.IsLockedApparel(worn[i]))
                return true;
        }
        return false;
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn?.apparel?.WornApparel == null) return;

        Apparel target = null;
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            if (Comp_LockableApparel.IsLockedApparel(worn[i]))
            {
                target = worn[i];
                break;
            }
        }
        if (target == null) return;

        if (!pawn.Dead && billDoer != null
            && (CheckSurgeryFail(billDoer, pawn, ingredients, part, bill)
                || (BodyFluid.Compat.RjwGenesCompat.UnbreakableKeepsLock(pawn)
                    && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))))
            return;

        Comp_LockableApparel lockComp = target.TryGetComp<Comp_LockableApparel>();
        string label = target.LabelCap;
        lockComp?.ForceClearLockWithoutRefund(pawn);

        if (!pawn.Dead)
        {
            int med = billDoer?.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
            float burnChance = Mathf.Clamp(0.55f - med * 0.035f, 0.12f, 0.55f);
            if (Rand.Chance(burnChance))
            {
                BodyPartRecord burnPart = part ?? pawn.RaceProps?.body?.corePart;
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Burn, Rand.RangeInclusive(2, 5), 0f, -1f, billDoer, burnPart));
            }
        }

        Messages.Message("BodyFluid.Lock.ForceRemoved".Translate(pawn.LabelShort, label),
            pawn, MessageTypeDefOf.NeutralEvent, false);
    }
}

/// <summary>原版手术账单：双人神经解绑（由同图存活且未倒地的脑内持钥者配合解除绑定并脱下锁定衣物，保留锁芯）。</summary>
public class Recipe_CoopNeuralUnbind : Recipe_Surgery
{
    static bool TryFindTargetAndKeyholder(Pawn patient, out Apparel targetApparel, out Comp_LockableApparel lockComp, out Pawn keyHolder)
    {
        targetApparel = null;
        lockComp = null;
        keyHolder = null;
        if (!RjwBondageHelper.Active || patient == null || patient.Dead || patient.MapHeld == null) return false;
        var worn = patient.apparel?.WornApparel;
        if (worn == null) return false;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LockableApparel lc = ap?.TryGetComp<Comp_LockableApparel>();
            if (lc == null || !lc.IsLocked) continue;

            Pawn holder = NeuralKeyringUtility.FindLiveKeyHolderOnMap(patient.MapHeld, lc.LockKey);
            if (holder == null || holder.Dead || holder.Destroyed || holder.Downed) continue;

            targetApparel = ap;
            lockComp = lc;
            keyHolder = holder;
            return true;
        }
        return false;
    }

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        => thing is Pawn patient && TryFindTargetAndKeyholder(patient, out _, out _, out _);

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (!TryFindTargetAndKeyholder(pawn, out Apparel ap, out Comp_LockableApparel lockComp, out Pawn keyHolder))
            return;

        string gearLabel = ap.LabelCap;
        if (!lockComp.UnlockAndRemove(keyHolder, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: true))
            return;

        HediffDef shockDef = BodyFluidDefOf.BodyFluid_NeuralUnbindShock
            ?? DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_NeuralUnbindShock");
        if (shockDef != null && !keyHolder.Dead && keyHolder.health?.hediffSet != null)
        {
            BodyPartRecord brain = keyHolder.health.hediffSet.GetBrain();
            Hediff shock = HediffMaker.MakeHediff(shockDef, keyHolder, brain);
            shock.Severity = 1f;
            keyHolder.health.AddHediff(shock, brain);
        }

        HediffDef traumaDef = BodyFluidDefOf.BodyFluid_LatexStripTrauma
            ?? DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_LatexStripTrauma");
        if (traumaDef != null && !pawn.Dead && pawn.health?.hediffSet != null)
        {
            Hediff trauma = HediffMaker.MakeHediff(traumaDef, pawn);
            trauma.Severity = 1f;
            pawn.health.AddHediff(trauma);
        }

        if (!pawn.Dead)
        {
            int med = billDoer?.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
            float burnDmg = Mathf.Clamp(6f - med * 0.25f, 1f, 6f);
            pawn.TakeDamage(new DamageInfo(DamageDefOf.Burn, burnDmg, 0f, -1f, billDoer, pawn.RaceProps?.body?.corePart));
        }

        Messages.Message("BodyFluid.CoopUnbind.Completed".Translate(pawn.LabelShort, gearLabel, keyHolder.LabelShort),
            pawn, MessageTypeDefOf.NeutralEvent, false);
    }
}
