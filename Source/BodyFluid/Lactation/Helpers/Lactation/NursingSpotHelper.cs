using System.Collections.Generic;
using System.Linq;
using Cumpilation.Leaking;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public static class NursingSpotHelper
{
    /// <summary>手/机双开时：挤奶台超过此直线格数则改用手，避免跑太远。</summary>
    public const float PreferMachineMaxCells = 28f;

    /// <summary>附近私密格搜索半径（吸奶/手挤找点）。</summary>
    public const float NursingPrivacySearchRadius = 25f;

    private static readonly List<Pawn> NursingPrivacyExcludeScratch = new();

    public static void ClearTransientCaches()
    {
        NursingPrivacyExcludeScratch.Clear();
    }

    /// <summary>暴露癖等：不主动找私密点。见 记忆库/要点.md。</summary>
    public static bool IgnoresNursingPrivacy(this Pawn pawn)
    {
        if (pawn?.story?.traits == null) return false;
        TraitDef exhibitionist = DefDatabase<TraitDef>.GetNamedSilentFail("Exhibitionist");
        return exhibitionist != null && pawn.story.traits.HasTrait(exhibitionist);
    }

    /// <summary>把参与者及其 Lover/Fiance/Spouse 填入 exclude（供 CanSeeDeflateSpot）。</summary>
    public static void FillNursingPrivacyExcludes(Pawn a, Pawn b, List<Pawn> into)
    {
        into.Clear();
        void AddWithPartners(Pawn p)
        {
            if (p == null || into.Contains(p)) return;
            into.Add(p);
            if (p.relations == null) return;
            foreach (DirectPawnRelation rel in p.relations.DirectRelations)
            {
                if (rel.def != PawnRelationDefOf.Lover
                    && rel.def != PawnRelationDefOf.Fiance
                    && rel.def != PawnRelationDefOf.Spouse)
                    continue;
                Pawn other = rel.otherPawn;
                if (other != null && !other.Destroyed && !into.Contains(other))
                    into.Add(other);
            }
        }
        AddWithPartners(a);
        AddWithPartners(b);
    }

    /// <summary>当前位置是否对旁观者私密（复用 LeakCum_PrivacyUtil.CanSeeDeflateSpot）。</summary>
    public static bool IsNursingSpotPrivate(IntVec3 pos, Map map, List<Pawn> exclude)
    {
        if (map == null || !pos.IsValid) return true;
        return !LeakCum_PrivacyUtil.CanSeeDeflateSpot(exclude, pos, map, out _);
    }

    public static bool IsNursingSpotPrivate(IntVec3 pos, Map map, Pawn a, Pawn b)
    {
        FillNursingPrivacyExcludes(a, b, NursingPrivacyExcludeScratch);
        return IsNursingSpotPrivate(pos, map, NursingPrivacyExcludeScratch);
    }

    /// <summary>
    /// 当前不私密且未豁免时，按卧室→附近室内→原地 找双方可达私密格。
    /// 关闭 Cumpilation 隐私开关、暴露癖、或已私密时直接返回 origin。
    /// </summary>
    public static IntVec3 FindPrivateNursingSpot(Pawn actor, Pawn partner, IntVec3 origin)
    {
        Map map = actor?.Map ?? partner?.Map;
        if (map == null || !origin.IsValid) return origin;
        if (actor != null && !actor.RaceProps.Humanlike) return origin;
        if (!Settings.EnablePrivacy) return origin;
        if (actor.IgnoresNursingPrivacy() || partner.IgnoresNursingPrivacy()) return origin;

        FillNursingPrivacyExcludes(actor, partner, NursingPrivacyExcludeScratch);
        if (IsNursingSpotPrivate(origin, map, NursingPrivacyExcludeScratch))
        {
            if (LactationSocialHelper.Enabled
                && LactationSocialHelper.ClassifyRoomAmbience(origin, map) != LactationSocialHelper.RoomAmbience.Cozy
                && TryFindNearbyPrivateCell(actor, partner, origin, map, 8f, NursingPrivacyExcludeScratch, out IntVec3 cozyNear)
                && LactationSocialHelper.ClassifyRoomAmbience(cozyNear, map) == LactationSocialHelper.RoomAmbience.Cozy)
                return cozyNear;
            return origin;
        }

        if (TryFindPrivateInOwnedBedrooms(actor, partner, map, NursingPrivacyExcludeScratch, out IntVec3 bedCell))
            return bedCell;
        if (TryFindNearbyPrivateCell(actor, partner, origin, map, NursingPrivacySearchRadius, NursingPrivacyExcludeScratch, out IntVec3 near))
            return near;
        return origin;
    }

    private static bool TryFindPrivateInOwnedBedrooms(Pawn actor, Pawn partner, Map map, List<Pawn> exclude, out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        IntVec3 best = IntVec3.Invalid;
        float bestDist = float.MaxValue;
        IntVec3 origin = actor?.Position ?? partner.Position;
        void ConsiderBed(Pawn owner)
        {
            Building_Bed bed = owner?.ownership?.OwnedBed;
            if (bed == null || bed.Map != map) return;
            Room room = bed.GetRoom();
            IEnumerable<IntVec3> cells = room != null && room.CellCount > 0
                ? room.Cells
                : GenRadial.RadialCellsAround(bed.Position, 2f, true);
            foreach (IntVec3 c in cells)
            {
                if (!IsReachablePrivateStandable(c, map, actor, partner, exclude)) continue;
                float d = c.DistanceToSquared(origin) - LactationSocialHelper.PrivateSpotAmbienceBonus(c, map) * 25f;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
        }
        ConsiderBed(actor);
        if (partner != null && partner != actor) ConsiderBed(partner);
        if (!best.IsValid) return false;
        cell = best;
        return true;
    }

    private static bool TryFindNearbyPrivateCell(Pawn actor, Pawn partner, IntVec3 origin, Map map, float radius, List<Pawn> exclude, out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        int checkedCells = 0;
        const int maxLosChecks = 48;
        IntVec3 best = IntVec3.Invalid;
        float bestScore = float.MaxValue;
        foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, radius, true))
        {
            if (!c.InBounds(map) || !c.Standable(map)) continue;
            if (!c.Roofed(map)) continue;
            if (++checkedCells > maxLosChecks) break;
            if (!IsReachablePrivateStandable(c, map, actor, partner, exclude)) continue;
            float score = c.DistanceToSquared(origin) - LactationSocialHelper.PrivateSpotAmbienceBonus(c, map) * 25f;
            if (score < bestScore)
            {
                bestScore = score;
                best = c;
            }
        }
        if (best.IsValid)
        {
            cell = best;
            return true;
        }
        checkedCells = 0;
        foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, radius, true))
        {
            if (!c.InBounds(map) || !c.Standable(map) || c.Roofed(map)) continue;
            if (++checkedCells > maxLosChecks / 2) break;
            if (!IsReachablePrivateStandable(c, map, actor, partner, exclude)) continue;
            cell = c;
            return true;
        }
        return false;
    }

    private static bool IsReachablePrivateStandable(IntVec3 c, Map map, Pawn actor, Pawn partner, List<Pawn> exclude)
    {
        if (!c.InBounds(map) || !c.Standable(map)) return false;
        if (actor != null
            && (c.IsForbidden(actor) || !c.InAllowedArea(actor) || !actor.CanReach(c, PathEndMode.OnCell, Danger.Some)))
            return false;
        if (partner != null && partner != actor
            && (c.IsForbidden(partner) || !c.InAllowedArea(partner) || !partner.CanReach(c, PathEndMode.OnCell, Danger.Some)))
            return false;
        return IsNursingSpotPrivate(c, map, exclude);
    }

    /// <summary>找可达挤奶台；<paramref name="maxDistCells"/> 非空时只考虑距 subject 不超过该格数的台。Yield 优先，其次隐私，再近。</summary>
    public static Building_Milking FindUsableMilkingBuilding(Pawn user, Pawn subject, float? maxDistCells = null)
    {
        if (user?.Map == null) return null;
        IntVec3 origin = subject != null ? subject.PositionHeld : user.PositionHeld;
        float maxSq = maxDistCells is float d ? d * d : -1f;
        bool privacyOn = Settings.EnablePrivacy && !user.IgnoresNursingPrivacy()
            && (subject == null || !subject.IgnoresNursingPrivacy());
        if (privacyOn)
            FillNursingPrivacyExcludes(user, subject, NursingPrivacyExcludeScratch);
        return user.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>()
            .Where(x =>
            {
                if (!x.CanBeUsedBy(user) || !user.CanReserveAndReach(x, PathEndMode.OnCell, Danger.Deadly))
                    return false;
                if (subject != null && subject.IsEntity)
                    return false;
                bool animalSubject = subject != null && !subject.RaceProps.Humanlike;
                bool animalStation = x.def == BodyFluidDefOf.BodyFluid_AnimalMilkingStation;
                if (animalSubject != animalStation)
                    return false;
                if (maxSq >= 0f && x.PositionHeld.DistanceToSquared(origin) > maxSq)
                    return false;
                return true;
            })
            .OrderByDescending(x => x.YieldOffset())
            .ThenByDescending(x => privacyOn && IsNursingSpotPrivate(x.PositionHeld, x.MapHeld, NursingPrivacyExcludeScratch) ? 1 : 0)
            .ThenBy(x => x.PositionHeld.DistanceToSquared(origin))
            .FirstOrDefault();
    }

    /// <summary>双开时近台优先；仅机则全图可达；仅手则 null。</summary>
    public static Building_Milking PickMilkingSpot(Pawn user, Pawn subject, bool allowHand, bool allowMachine)
    {
        if (!allowMachine) return null;
        if (allowHand)
            return FindUsableMilkingBuilding(user, subject, PreferMachineMaxCells);
        return FindUsableMilkingBuilding(user, subject);
    }
}