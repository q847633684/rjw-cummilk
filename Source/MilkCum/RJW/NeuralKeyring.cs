using System;
using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>单枚加密密钥条目（与 RJW CompHoloCryptoStamped 32 位大写十六进制格式兼容）。</summary>
public class NeuralKeyEntry : IExposable
{
    public string name;
    public string key;
    public string itemLabel;

    public NeuralKeyEntry() { }

    public NeuralKeyEntry(string name, string key, string itemLabel)
    {
        this.name = name;
        this.key = key;
        this.itemLabel = itemLabel;
    }

    public NeuralKeyEntry Clone() => new(name, key, itemLabel);

    public void ExposeData()
    {
        Scribe_Values.Look(ref name, "name");
        Scribe_Values.Look(ref key, "key");
        Scribe_Values.Look(ref itemLabel, "itemLabel");
    }
}

public class CompProperties_NeuralKeyringStorage : CompProperties
{
    public CompProperties_NeuralKeyringStorage()
    {
        compClass = typeof(Comp_NeuralKeyringStorage);
    }
}

/// <summary>植入体物品侧密钥存储：确保手术摘除（含尸体）后密钥随芯片保留。</summary>
public class Comp_NeuralKeyringStorage : ThingComp
{
    List<NeuralKeyEntry> keys = new();

    public IReadOnlyList<NeuralKeyEntry> Keys => keys;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref keys, "MilkCum.NeuralKeys", LookMode.Deep);
        keys ??= new List<NeuralKeyEntry>();
    }

    public override bool AllowStackWith(Thing other) => false;

    public void SetKeysFrom(IEnumerable<NeuralKeyEntry> source)
    {
        keys.Clear();
        if (source == null) return;
        foreach (NeuralKeyEntry entry in source)
        {
            if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
            if (!ContainsKey(entry.key))
                keys.Add(entry.Clone());
        }
    }

    public bool ContainsKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        for (int i = 0; i < keys.Count; i++)
        {
            if (string.Equals(keys[i]?.key, key, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public void ClearKeys() => keys.Clear();

    public override string CompInspectStringExtra()
    {
        if (keys.Count == 0)
            return "MilkCum.NeuralKeyring.InspectCount".Translate(0);

        var sb = new StringBuilder();
        sb.Append("MilkCum.NeuralKeyring.InspectCount".Translate(keys.Count));
        int show = Math.Min(keys.Count, 4);
        for (int i = 0; i < show; i++)
        {
            NeuralKeyEntry e = keys[i];
            sb.AppendLine();
            sb.Append("  - ").Append(e.name ?? "?").Append(" (").Append(e.itemLabel ?? "?").Append(')');
        }
        if (keys.Count > show)
        {
            sb.AppendLine();
            sb.Append("  ...");
        }
        return sb.ToString();
    }
}

public class HediffCompProperties_NeuralKeyring : HediffCompProperties
{
    public HediffCompProperties_NeuralKeyring()
    {
        compClass = typeof(HediffComp_NeuralKeyring);
    }
}

/// <summary>脑部神经密钥环 Hediff 组件：严格唯一密钥，导入即销毁实体钥匙，导出即移除条目。</summary>
public class HediffComp_NeuralKeyring : HediffComp
{
    List<NeuralKeyEntry> keys = new();

    public IReadOnlyList<NeuralKeyEntry> Keys => keys;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Collections.Look(ref keys, "MilkCum.NeuralKeys", LookMode.Deep);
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

    public bool AddKey(string name, string key, string itemLabel)
    {
        if (string.IsNullOrEmpty(key) || HasKey(key)) return false;
        keys.Add(new NeuralKeyEntry(name, key, itemLabel));
        return true;
    }

    public void AddKeysFrom(IEnumerable<NeuralKeyEntry> source)
    {
        if (source == null) return;
        foreach (NeuralKeyEntry entry in source)
        {
            if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
            AddKey(entry.name, entry.key, entry.itemLabel);
        }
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
                return true;
            }
        }
        return false;
    }

    public bool TryRemoveKey(string key) => TryTakeKey(key, out _);

    public void ClearKeys() => keys.Clear();

    public override string CompTipStringExtra
    {
        get
        {
            var sb = new StringBuilder();
            sb.Append("MilkCum.NeuralKeyring.InspectCount".Translate(keys.Count));
            for (int i = 0; i < keys.Count; i++)
            {
                NeuralKeyEntry e = keys[i];
                sb.AppendLine();
                sb.Append("  - ").Append(e.name ?? "?").Append(" (").Append(e.itemLabel ?? "?").Append(')');
            }
            return sb.ToString();
        }
    }

    public override IEnumerable<Gizmo> CompGetGizmos()
    {
        foreach (Gizmo g in base.CompGetGizmos())
            yield return g;

        if (!RjwBondageHelper.Active) yield break;
        Pawn pawn = Pawn;
        if (pawn == null || !pawn.IsColonistPlayerControlled || pawn.Dead) yield break;

        yield return new Command_Action
        {
            defaultLabel = "MilkCum.NeuralKeyring.GizmoLabel".Translate(keys.Count),
            defaultDesc = "MilkCum.NeuralKeyring.GizmoDesc".Translate(),
            icon = NeuralKeyringUtility.GizmoIcon,
            action = () => OpenExportMenu(pawn)
        };
    }

    void OpenExportMenu(Pawn pawn)
    {
        var options = new List<FloatMenuOption>();
        if (keys.Count == 0)
        {
            options.Add(new FloatMenuOption("MilkCum.NeuralKeyring.Empty".Translate(), null));
        }
        else
        {
            for (int i = 0; i < keys.Count; i++)
            {
                NeuralKeyEntry entry = keys[i];
                string keyCopy = entry.key;
                string label = "MilkCum.NeuralKeyring.ExportOption".Translate(entry.name ?? "?", entry.itemLabel ?? "?");
                options.Add(new FloatMenuOption(label, () =>
                {
                    NeuralKeyringUtility.ExportKeyToPhysicalHolokey(pawn, keyCopy);
                }));
            }
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}

[StaticConstructorOnStartup]
public static class NeuralKeyringUtility
{
    static Texture2D _gizmoIcon;
    public static Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Pawn/Humanlike/Apparel/Bondage/holokey", reportFailure: false)
            ?? BaseContent.BadTex;

    public static HediffWithComps GetKeyringHediff(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return null;
        HediffDef def = MilkCumDefOf.MilkCum_NeuralKeyring
            ?? DefDatabase<HediffDef>.GetNamedSilentFail("MilkCum_NeuralKeyring");
        if (def == null) return null;
        return pawn.health.hediffSet.GetFirstHediffOfDef(def) as HediffWithComps;
    }

    public static HediffComp_NeuralKeyring GetKeyring(Pawn pawn)
        => GetKeyringHediff(pawn)?.TryGetComp<HediffComp_NeuralKeyring>();

    public static bool HasKeyring(Pawn pawn) => GetKeyring(pawn) != null;

    public static bool HasKey(Pawn pawn, string key) => GetKeyring(pawn)?.HasKey(key) == true;

    public static bool ImportPhysicalHolokey(Pawn pawn, Thing holokey)
    {
        if (!RjwBondageHelper.Active || pawn == null || holokey == null || holokey.Destroyed)
            return false;

        HediffComp_NeuralKeyring keyring = GetKeyring(pawn);
        if (keyring == null) return false;

        if (!RjwBondageHelper.TryReadPhysicalHolokey(holokey, out string name, out string key))
            return false;

        if (keyring.HasKey(key))
        {
            Messages.Message("MilkCum.NeuralKeyring.DuplicateKey".Translate(name ?? "?"), pawn, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        string itemLabel = FindLabelForKey(pawn, key) ?? holokey.def.label;
        if (!keyring.AddKey(name, key, itemLabel))
            return false;

        RjwBondageHelper.RemoveAndDestroyThing(holokey);
        Messages.Message("MilkCum.NeuralKeyring.Imported".Translate(name ?? "?"), pawn, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    public static bool ExportKeyToPhysicalHolokey(Pawn pawn, string key)
    {
        if (!RjwBondageHelper.Active || pawn == null || string.IsNullOrEmpty(key))
            return false;

        HediffComp_NeuralKeyring keyring = GetKeyring(pawn);
        if (keyring == null) return false;

        if (!keyring.TryTakeKey(key, out NeuralKeyEntry entry))
            return false;

        Thing holokey = RjwBondageHelper.CreateStampedHolokey(entry.name, entry.key);
        if (holokey == null)
        {
            keyring.AddKey(entry.name, entry.key, entry.itemLabel);
            return false;
        }

        if (!RjwBondageHelper.GiveThingToPawnOrDrop(holokey, pawn, pawn))
        {
            holokey.Destroy();
            keyring.AddKey(entry.name, entry.key, entry.itemLabel);
            return false;
        }

        Messages.Message("MilkCum.NeuralKeyring.Exported".Translate(entry.name ?? "?"), pawn, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    public static bool ExtractKeyringFromPawn(Pawn pawn, IntVec3 dropPos, Map map, out Thing implantItem)
    {
        implantItem = null;
        HediffWithComps hediff = GetKeyringHediff(pawn);
        HediffComp_NeuralKeyring comp = hediff?.TryGetComp<HediffComp_NeuralKeyring>();
        if (hediff == null || comp == null) return false;

        ThingDef implantDef = MilkCumDefOf.MilkCum_NeuralKeyringImplant
            ?? DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_NeuralKeyringImplant");
        if (implantDef == null) return false;

        implantItem = ThingMaker.MakeThing(implantDef);
        Comp_NeuralKeyringStorage storage = implantItem.TryGetComp<Comp_NeuralKeyringStorage>();
        storage?.SetKeysFrom(comp.Keys);

        comp.ClearKeys();
        pawn.health.RemoveHediff(hediff);

        if (map != null && dropPos.IsValid)
            GenPlace.TryPlaceThing(implantItem, dropPos, map, ThingPlaceMode.Near);

        Messages.Message("MilkCum.NeuralKeyring.Extracted".Translate(pawn.LabelShort, storage?.Keys.Count ?? 0),
            implantItem, MessageTypeDefOf.SilentInput, false);
        return true;
    }

    static string FindLabelForKey(Pawn pawn, string key)
    {
        Map map = pawn?.MapHeld;
        if (map?.mapPawns == null || string.IsNullOrEmpty(key)) return null;
        var pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            var worn = pawns[i]?.apparel?.WornApparel;
            if (worn == null) continue;
            for (int j = 0; j < worn.Count; j++)
            {
                Comp_LockableApparel lockComp = worn[j]?.TryGetComp<Comp_LockableApparel>();
                if (lockComp != null && lockComp.IsLocked && string.Equals(lockComp.LockKey, key, StringComparison.Ordinal))
                    return worn[j].def.label;
                if (RjwBondageHelper.ApparelMatchesCryptoKey(worn[j], key))
                    return worn[j].def.label;
            }
        }
        return null;
    }
}

/// <summary>安装神经密钥环：将芯片内已有密钥无损迁入脑部 Hediff（手术失败时保护带钥芯片不丢失）。</summary>
public class Recipe_InstallNeuralKeyring : Recipe_InstallImplant
{
    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        List<NeuralKeyEntry> savedKeys = null;
        if (ingredients != null)
        {
            for (int i = 0; i < ingredients.Count; i++)
            {
                Comp_NeuralKeyringStorage storage = ingredients[i]?.TryGetComp<Comp_NeuralKeyringStorage>();
                if (storage == null || storage.Keys.Count == 0) continue;
                savedKeys ??= new List<NeuralKeyEntry>();
                for (int j = 0; j < storage.Keys.Count; j++)
                    savedKeys.Add(storage.Keys[j].Clone());
            }
        }

        base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

        if (savedKeys == null || savedKeys.Count == 0) return;

        HediffComp_NeuralKeyring keyring = NeuralKeyringUtility.GetKeyring(pawn);
        if (keyring != null)
        {
            keyring.AddKeysFrom(savedKeys);
            return;
        }

        // 手术失败导致芯片被消耗时退回带钥芯片，避免全图唯一密钥永久软锁。
        ThingDef implantDef = MilkCumDefOf.MilkCum_NeuralKeyringImplant
            ?? DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_NeuralKeyringImplant");
        if (implantDef == null) return;
        Thing refund = ThingMaker.MakeThing(implantDef);
        refund.TryGetComp<Comp_NeuralKeyringStorage>()?.SetKeysFrom(savedKeys);
        IntVec3 pos = billDoer?.PositionHeld ?? pawn.PositionHeld;
        Map map = billDoer?.MapHeld ?? pawn.MapHeld;
        if (map != null && pos.IsValid)
            GenPlace.TryPlaceThing(refund, pos, map, ThingPlaceMode.Near);
        Messages.Message("MilkCum.NeuralKeyring.InstallFailedRefund".Translate(pawn.LabelShort, savedKeys.Count),
            refund, MessageTypeDefOf.NegativeEvent, false);
    }
}

/// <summary>摘除神经密钥环：将脑部 Hediff 中的密钥完整迁回掉落芯片（支持尸体摘除）。</summary>
public class Recipe_RemoveNeuralKeyring : Recipe_Surgery
{
    public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
    {
        if (pawn?.health?.hediffSet == null || recipe?.removesHediff == null) yield break;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.def == recipe.removesHediff && h.Part != null)
                yield return h.Part;
        }
    }

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        return thing is Pawn pawn && NeuralKeyringUtility.HasKeyring(pawn);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || !NeuralKeyringUtility.HasKeyring(pawn)) return;

        if (!pawn.Dead && billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
            return;

        IntVec3 dropPos = billDoer?.PositionHeld ?? pawn.PositionHeld;
        Map map = billDoer?.MapHeld ?? pawn.MapHeld;
        NeuralKeyringUtility.ExtractKeyringFromPawn(pawn, dropPos, map, out _);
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

        if (!pawn.Dead && billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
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

        Messages.Message("MilkCum.Lock.ForceRemoved".Translate(pawn.LabelShort, label),
            pawn, MessageTypeDefOf.NeutralEvent, false);
    }
}
