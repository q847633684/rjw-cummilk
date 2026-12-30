using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>
/// 液氮冻精罐（1×1，50W，12 堆）：通电或余冷期间为格内样品提供零衰减冷冻保存，断电后保有 3 天余冷。
/// </summary>
public class Building_CryoSemenBank : Building_Storage
{
    public const float MaxReserveDays = 3f;

    static readonly HashSet<Building_CryoSemenBank> SpawnedBanks = new();
    static readonly Dictionary<Map, Dictionary<IntVec3, Building_CryoSemenBank>> BanksByMapCell = new();

    float insulationReserveDays = MaxReserveDays;
    CompPowerTrader powerComp;

    public bool IsPowered => BuildingPowerUtility.IsPowered(this);
    public bool IsCryoActive => IsPowered || insulationReserveDays > 0.001f;
    public float ReserveDaysRemaining => insulationReserveDays;

    public static bool HasAnyActiveBank
    {
        get
        {
            if (SpawnedBanks.Count == 0) return false;
            foreach (Building_CryoSemenBank bank in SpawnedBanks)
            {
                if (bank != null && bank.Spawned && !bank.Destroyed && bank.IsCryoActive)
                    return true;
            }
            return false;
        }
    }

    public static bool IsCellInActiveCryoBank(Map map, IntVec3 cell)
    {
        if (map == null || BanksByMapCell.Count == 0) return false;
        if (!BanksByMapCell.TryGetValue(map, out Dictionary<IntVec3, Building_CryoSemenBank> cells))
            return false;
        return cells.TryGetValue(cell, out Building_CryoSemenBank bank)
            && bank != null && bank.Spawned && !bank.Destroyed && bank.IsCryoActive;
    }

    public static void ClearTransientCaches()
    {
        SpawnedBanks.Clear();
        BanksByMapCell.Clear();
    }

    void RegisterBank(Map map)
    {
        if (map == null) return;
        SpawnedBanks.Add(this);
        if (!BanksByMapCell.TryGetValue(map, out Dictionary<IntVec3, Building_CryoSemenBank> cells))
        {
            cells = new Dictionary<IntVec3, Building_CryoSemenBank>();
            BanksByMapCell[map] = cells;
        }
        foreach (IntVec3 cell in this.OccupiedRect())
            cells[cell] = this;
    }

    void UnregisterBank(Map map)
    {
        SpawnedBanks.Remove(this);
        if (map == null || !BanksByMapCell.TryGetValue(map, out Dictionary<IntVec3, Building_CryoSemenBank> cells))
            return;
        foreach (IntVec3 cell in this.OccupiedRect())
        {
            if (cells.TryGetValue(cell, out Building_CryoSemenBank existing) && existing == this)
                cells.Remove(cell);
        }
        if (cells.Count == 0)
            BanksByMapCell.Remove(map);
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
        RegisterBank(map);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        UnregisterBank(Map);
        base.DeSpawn(mode);
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        UnregisterBank(Map);
        base.Destroy(mode);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref insulationReserveDays, "BodyFluid.CryoBank.ReserveDays", MaxReserveDays);
    }

    public override void TickRare()
    {
        base.TickRare();
        float days = GenTicks.TickRareInterval / (float)GenDate.TicksPerDay;
        insulationReserveDays = ColdReserveUtility.TickDays(insulationReserveDays, IsPowered, days, MaxReserveDays);
    }

    public static bool IsInActiveCryoBank(Thing thing)
    {
        if (thing == null || !thing.Spawned || thing.Map == null) return false;
        return IsCellInActiveCryoBank(thing.Map, thing.Position);
    }

    public override string GetInspectString()
    {
        var sb = new StringBuilder();
        string baseStr = base.GetInspectString();
        if (!string.IsNullOrEmpty(baseStr))
            sb.AppendLine(baseStr);

        if (IsPowered)
            sb.Append("BodyFluid.CryoBank.Active".Translate());
        else if (insulationReserveDays > 0.001f)
            sb.Append("BodyFluid.CryoBank.Reserve".Translate(insulationReserveDays.ToString("F1")));
        else
            sb.Append("BodyFluid.CryoBank.Offline".Translate());

        if (Spawned && Map != null)
        {
            int highVitCount = 0;
            var things = Position.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
            {
                Comp_DonorSemen sample = things[i]?.TryGetComp<Comp_DonorSemen>();
                if (sample != null && sample.EffectiveVitality() >= 0.90f)
                    highVitCount += things[i].stackCount;
            }
            if (highVitCount > 0)
            {
                sb.AppendLine();
                sb.Append("BodyFluid.CryoBank.HighVitalitySamples".Translate(highVitCount));
            }
        }

        return sb.ToString().TrimEnd();
    }
}
