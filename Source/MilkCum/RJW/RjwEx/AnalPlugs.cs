using System.Linq;
using RimWorld;
using Verse;
using rjw;
using UnityEngine;

namespace rjwex;

/// <summary>
/// Ported from rjw-ex when that mod is absent (LoadFolders IfModNotActive). Same type names for Def Class=.
/// </summary>
public class anal_plug_def : bondage_gear_def
{
    public int plug_size = 0; // 0 expandable; 1–3 S/M/L
    public float retentionBonus;
    public float stretchTarget;
    public float prostateBoost;
}

public static class PluggedHediffUtil
{
    static HediffDef _plugged;
    static ThingDef _holokey;

    public static HediffDef Def
        => _plugged ??= DefDatabase<HediffDef>.GetNamedSilentFail("Plugged");

    /// <summary>BUG-07：Holokey Def 缓存（原 ThingDef.Named 在缺 Def 时直接抛异常）。</summary>
    public static ThingDef HolokeyDef
        => _holokey ??= DefDatabase<ThingDef>.GetNamedSilentFail("Holokey");

    /// <summary>肛塞 hediff 在肛门部位；佩戴且上锁或后庭闭口时不能使用 DBH 如厕 Job。</summary>
    public static bool BlocksToilet(Pawn pawn)
    {
        MilkCum.Milk.Comps.Comp_NanoBodysuit nano = MilkCum.Milk.Helpers.NanoBodysuitUtility.GetWornComp(pawn);
        HediffDef plugged = Def;
        if (plugged != null && pawn?.health?.hediffSet?.HasHediff(plugged) == true)
        {
            bool unlockedBuiltIn = nano != null
                && nano.AddedPlug
                && !nano.AnusLocked;
            if (!unlockedBuiltIn)
                return true;
        }
        if (nano != null && nano.BodyForm != MilkCum.Milk.Helpers.NanoBodyForm.None && !nano.OpenAnus && nano.AnusLocked)
            return true;
        return MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
    }
}

public class anal_plug_soul : bondage_gear_soul
{
    // rows: plug_size 0–3; cols: 0=bionic, 1–5=natural micro…gaping
    static readonly float[,] SeverityTable =
    {
        { 0.6f, 0.6f, 0.6f, 0.6f, 0.4f, 0.4f },
        { 0.4f, 0.4f, 0.2f, 0.2f, 0.1f, 0.1f },
        { 0.4f, 0.6f, 0.4f, 0.2f, 0.1f, 0.1f },
        { 0.6f, 0.8f, 0.6f, 0.4f, 0.2f, 0.1f }
    };

    public override void on_wear(Pawn wearer, Apparel gear)
    {
        var def = (anal_plug_def)gear.def;
        var anus = wearer.GetAnusList();
        if (!anus.NullOrEmpty())
        {
            Hediff anusHd = wearer.health.hediffSet.hediffs.FirstOrDefault(hed =>
                (hed is Hediff_NaturalSexPart || hed is Hediff_ArtificialSexPart)
                && hed.def.defName.ToLower().Contains("anus"));

            if (anusHd != null)
            {
                int aSize = anusHd is Hediff_ArtificialSexPart
                    ? 0
                    : Mathf.Clamp(anusHd.CurStageIndex + 1, 1, 5);
                int plug = def.plug_size;
                if (plug < 0) plug = 0;
                if (plug > 3) plug = 3;

                HediffDef pluggedDef = PluggedHediffUtil.Def;
                if (pluggedDef != null
                    && MilkCum.Milk.Permissions.BodyPortResolver.IsPortPhysicallyPresent(wearer, MilkCum.Milk.Data.UnifiedBodyPort.Anus))
                {
                    BodyPartRecord targetPart = MilkCum.Milk.Fluids.FluidInfusionUtility.FindPart(
                        wearer, MilkCum.Milk.Fluids.FluidInfusionChamber.Anus) ?? anusHd.Part;
                    Hediff plugged = wearer.health.AddHediff(pluggedDef, targetPart);
                    plugged.Severity = SeverityTable[plug, aSize];
                }
            }
        }

        var gearStamp = gear.TryGetComp<CompHoloCryptoStamped>();
        if (gearStamp == null) return;

        // BUG-07：Holokey Def 判空；inventory 判空（动物等无背包时不再 NRE）。
        ThingDef holokeyDef = PluggedHediffUtil.HolokeyDef;
        if (holokeyDef == null) return;
        Thing key = ThingMaker.MakeThing(holokeyDef);
        key.TryGetComp<CompHoloCryptoStamped>()?.copy_stamp_from(gearStamp);
        if (wearer.Map != null)
            GenSpawn.Spawn(key, wearer.Position, wearer.Map);
        else if (wearer.inventory != null)
            wearer.inventory.TryAddItemNotForSale(key);
    }

    public override void on_remove(Apparel gear, Pawn formerWearer)
    {
        HediffDef pluggedDef = PluggedHediffUtil.Def;
        if (pluggedDef == null) return;
        Hediff hed = formerWearer.health.hediffSet.GetFirstHediffOfDef(pluggedDef);
        if (hed != null)
            formerWearer.health.RemoveHediff(hed);
    }
}

public class anal_plug : bondage_gear
{
}
