using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;

namespace BodyFluid.Compat;

/// <summary>DBH 温泉深度联动（DubsBadHygieneCompat 分部）。</summary>
public static partial class DubsBadHygieneCompat
{
    static bool RoomHasHotSpring(Room room)
    {
        if (room?.ContainedAndAdjacentThings == null) return false;
        foreach (Thing t in room.ContainedAndAdjacentThings)
        {
            string n = t?.def?.defName;
            if (n == null) continue;
            if (n.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Hotspring", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    /// <summary>小人是否正处于温泉房内并正在泡温泉（或站在温泉格上）。先 O(1) 判 Job 与脚下格，再查房间。</summary>
    public static bool IsPawnInHotSpring(Pawn pawn)
    {
        if (!BodyFluidSettings.enableDbhHotSpringDeep || pawn == null || !pawn.Spawned) return false;
        bool likelySoaking = false;
        string jobName = pawn.CurJobDef?.defName;
        if (jobName != null && (jobName.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0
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
                string dn = things[i]?.def?.defName;
                if (dn != null && dn.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0)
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
