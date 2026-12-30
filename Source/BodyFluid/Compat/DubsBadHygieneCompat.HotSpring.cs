using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;

namespace BodyFluid.Compat;

/// <summary>DBH 温泉 / 热水浴缸 / 桑拿深度联动（DubsBadHygieneCompat 分部）。</summary>
public static partial class DubsBadHygieneCompat
{
    static bool IsThermalBathDefName(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return false;
        return defName.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("HotTub", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Sauna", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static bool RoomHasHotSpring(Room room)
    {
        if (room == null) return false;
        if (room.Role?.defName == "SaunaRoom") return true;
        if (room.ContainedAndAdjacentThings == null) return false;
        foreach (Thing t in room.ContainedAndAdjacentThings)
        {
            if (IsThermalBathDefName(t?.def?.defName))
                return true;
        }
        return false;
    }

    /// <summary>小人是否正处于温泉/热水浴缸/桑拿房内并正在理疗（或站在对应建筑格上）。先 O(1) 判 Job 与脚下格，再查房间。</summary>
    public static bool IsPawnInHotSpring(Pawn pawn)
    {
        if (!BodyFluidSettings.enableDbhHotSpringDeep || pawn == null || !pawn.Spawned) return false;
        bool likelySoaking = false;
        string jobName = pawn.CurJobDef?.defName;
        if (jobName != null && (jobName.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("HotTub", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Sauna", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Bath", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Soak", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            likelySoaking = true;
        }
        else if (pawn.Map != null)
        {
            List<Thing> things = pawn.Position.GetThingList(pawn.Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (IsThermalBathDefName(things[i]?.def?.defName))
                {
                    likelySoaking = true;
                    break;
                }
            }
        }
        if (!likelySoaking) return false;
        Room room = pawn.GetRoom();
        return room != null && RoomHasHotSpring(room);
    }
}
