using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

/// <summary>
/// 液氮冻精罐（1×1，50W，12 堆）：通电或余冷期间为格内样品提供零衰减冷冻保存，断电后保有 3 天余冷。
/// </summary>
public class Building_CryoSemenBank : Building_Storage
{
    public const float MaxReserveDays = 3f;

    float insulationReserveDays = MaxReserveDays;
    CompPowerTrader powerComp;

    public bool IsPowered => powerComp == null || powerComp.PowerOn;
    public bool IsCryoActive => IsPowered || insulationReserveDays > 0.001f;
    public float ReserveDaysRemaining => insulationReserveDays;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref insulationReserveDays, "MilkCum.CryoBank.ReserveDays", MaxReserveDays);
    }

    public override void TickRare()
    {
        base.TickRare();
        float days = GenTicks.TickRareInterval / (float)GenDate.TicksPerDay;
        if (IsPowered)
            insulationReserveDays = Mathf.Min(MaxReserveDays, insulationReserveDays + days * 3f);
        else
            insulationReserveDays = Mathf.Max(0f, insulationReserveDays - days);

        if (!IsCryoActive || Map == null) return;

        var things = Position.GetThingList(Map);
        for (int i = 0; i < things.Count; i++)
        {
            Thing t = things[i];
            if (t == null || t == this || t.def?.category != ThingCategory.Item) continue;
            CompRottable rot = t.TryGetComp<CompRottable>();
            if (rot != null && rot.RotProgress > 0f)
                rot.RotProgress = Mathf.Max(0f, rot.RotProgress - GenTicks.TickRareInterval);
        }
    }

    public static bool IsInActiveCryoBank(Thing thing)
    {
        if (thing == null || !thing.Spawned || thing.Map == null) return false;
        var things = thing.Position.GetThingList(thing.Map);
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is Building_CryoSemenBank bank && bank.IsCryoActive)
                return true;
        }
        return false;
    }

    public override string GetInspectString()
    {
        var sb = new StringBuilder();
        string baseStr = base.GetInspectString();
        if (!string.IsNullOrEmpty(baseStr))
            sb.AppendLine(baseStr);

        if (IsPowered)
            sb.Append("MilkCum.CryoBank.Active".Translate());
        else if (insulationReserveDays > 0.001f)
            sb.Append("MilkCum.CryoBank.Reserve".Translate(insulationReserveDays.ToString("F1")));
        else
            sb.Append("MilkCum.CryoBank.Offline".Translate());

        return sb.ToString().TrimEnd();
    }
}
