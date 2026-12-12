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
}

public static class PluggedHediffUtil
{
    static HediffDef _plugged;

    public static HediffDef Def
        => _plugged ??= DefDatabase<HediffDef>.GetNamedSilentFail("Plugged");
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
                if (pluggedDef != null)
                {
                    Hediff plugged = wearer.health.AddHediff(pluggedDef, anusHd.Part);
                    plugged.Severity = SeverityTable[plug, aSize];
                }
            }
        }

        var gearStamp = gear.TryGetComp<CompHoloCryptoStamped>();
        if (gearStamp == null) return;

        Thing key = ThingMaker.MakeThing(ThingDef.Named("Holokey"));
        key.TryGetComp<CompHoloCryptoStamped>()?.copy_stamp_from(gearStamp);
        if (wearer.Map != null)
            GenSpawn.Spawn(key, wearer.Position, wearer.Map);
        else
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
