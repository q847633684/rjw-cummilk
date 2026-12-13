using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Jobs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using MilkCum.Compat;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// Batch 2：房间氛围 / 伴侣陪护 / 紧急代哺 / 茶话会 / 乳腺照护 / 依恋。见 记忆库/逻辑.md §12.15。
/// </summary>
public static class LactationSocialHelper
{
    public enum RoomAmbience : byte { None = 0, Cozy = 1, Industrial = 2 }

    const int AmbienceCacheTicks = 120;
    const int ComfortCooldownTicks = 6000;
    const int BreastCareCooldownTicks = 8000;
    const int TeaGatherCooldownTicks = 120000;
    const int EmergencyWetNursePerBabyCooldown = 60000;

    static readonly Dictionary<(int mapId, int roomId), (int tick, RoomAmbience amb)> RoomCache = new();
    /// <summary>记录上次触发 tick；用 now - last 判断冷却，避免读档 TicksGame 回退锁死。</summary>
    static readonly Dictionary<int, int> EmergencyWetNurseLastTick = new();
    static int _mapTeaLastTick = -1;
    static int _mapTeaMapId = -1;

    public static bool Enabled => MilkCumSettings.enableLactationSocial;

    internal static void ClearTransientCaches()
    {
        RoomCache.Clear();
        EmergencyWetNurseLastTick.Clear();
        _mapTeaLastTick = -1;
        _mapTeaMapId = -1;
    }

    /// <summary>修剪房间氛围缓存与代哺冷却键。</summary>
    internal static void PruneTransientCaches(int now)
    {
        if (RoomCache.Count > 0)
        {
            List<(int mapId, int roomId)> staleRooms = null;
            foreach (var kv in RoomCache)
            {
                if (now < kv.Value.tick || now - kv.Value.tick >= AmbienceCacheTicks * 4)
                {
                    staleRooms ??= new List<(int, int)>();
                    staleRooms.Add(kv.Key);
                }
            }
            if (staleRooms != null)
                for (int i = 0; i < staleRooms.Count; i++)
                    RoomCache.Remove(staleRooms[i]);
        }
        EmTransientCache.PruneByLastTick(EmergencyWetNurseLastTick, now, EmergencyWetNursePerBabyCooldown * 2);
        if (_mapTeaLastTick >= 0 && (now < _mapTeaLastTick || now - _mapTeaLastTick >= TeaGatherCooldownTicks * 2))
        {
            _mapTeaLastTick = -1;
            _mapTeaMapId = -1;
        }
    }

    public static RoomAmbience ClassifyRoomAmbience(IntVec3 cell, Map map)
    {
        if (!Enabled || map == null || !cell.IsValid) return RoomAmbience.None;
        Room room = cell.GetRoom(map);
        if (room == null || room.PsychologicallyOutdoors) return RoomAmbience.None;

        var key = (map.uniqueID, room.ID);
        int now = Find.TickManager.TicksGame;
        if (RoomCache.TryGetValue(key, out var cached)
            && now >= cached.tick && now - cached.tick < AmbienceCacheTicks)
            return cached.amb;

        RoomAmbience amb = ClassifyRoom(room, map);
        RoomCache[key] = (now, amb);
        return amb;
    }

    static RoomAmbience ClassifyRoom(Room room, Map map)
    {
        int milkingCount = 0;
        foreach (Building_Milking b in map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>())
        {
            if (b.GetRoom() == room) milkingCount++;
        }
        float clean = room.GetStat(RoomStatDefOf.Cleanliness);
        if (milkingCount >= 2 || (milkingCount >= 1 && clean < -0.5f))
            return RoomAmbience.Industrial;

        // 静态氛围：不查旁观者隐私（FindPrivateNursingSpot 已带完整 exclude）
        float beauty = room.GetStat(RoomStatDefOf.Beauty);
        if (!room.PsychologicallyOutdoors && clean >= 0f && beauty >= 0.5f && milkingCount <= 1)
            return RoomAmbience.Cozy;
        return RoomAmbience.None;
    }

    /// <summary>温馨室格排序加分（越大越优先）。</summary>
    public static float PrivateSpotAmbienceBonus(IntVec3 cell, Map map)
    {
        if (!Enabled) return 0f;
        return ClassifyRoomAmbience(cell, map) == RoomAmbience.Cozy ? 3f : 0f;
    }

    public static float GatherLetdownAmbienceMult(Pawn subject)
    {
        if (!Enabled || subject?.Map == null) return 1f;
        return ClassifyRoomAmbience(subject.Position, subject.Map) switch
        {
            RoomAmbience.Cozy => 1.1f,
            _ => 1f
        };
    }

    public static float GatherYieldAmbienceMult(Pawn subject, Building_Milking spot)
    {
        if (!Enabled || spot == null || subject?.Map == null) return 1f;
        if (ClassifyRoomAmbience(spot.Position, subject.Map) == RoomAmbience.Industrial)
            return 1.08f;
        return 1f;
    }

    public static void NotifyGatherAmbienceEffects(Pawn subject, Building_Milking spot)
    {
        if (!Enabled || subject?.Map == null) return;
        IntVec3 pos = spot != null ? spot.Position : subject.Position;
        RoomAmbience amb = ClassifyRoomAmbience(pos, subject.Map);
        if (amb == RoomAmbience.Cozy)
        {
            if (MilkCumSettings.enableInflammationModel)
                subject.LactatingHediffComp()?.ReduceInflammation(0.01f);
            TryGain(subject, MilkCumDefOf.MilkCum_CozyNursingAmbience);
        }
        else if (amb == RoomAmbience.Industrial && !ExemptsLivestockShame(subject))
        {
            TryGain(subject, MilkCumDefOf.MilkCum_IndustrialMilkingShame);
        }
    }

    public static void NotifyBreastfeedAmbience(Pawn feeder)
    {
        if (!Enabled || feeder?.Map == null) return;
        if (ClassifyRoomAmbience(feeder.Position, feeder.Map) == RoomAmbience.Cozy)
        {
            if (MilkCumSettings.enableInflammationModel)
                feeder.LactatingHediffComp()?.ReduceInflammation(0.01f);
            TryGain(feeder, MilkCumDefOf.MilkCum_CozyNursingAmbience);
        }
    }

    public static bool ExemptsLivestockShame(Pawn p)
    {
        if (p?.story?.traits == null) return false;
        TraitDef masochist = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
        if (masochist != null && p.story.traits.HasTrait(masochist)) return true;
        return IdeoCompat.HasPrecept(p, "MilkCum_Milking_RanchUtility");
    }

    public static bool IndustrialLowersLivestockThreshold(Pawn p)
    {
        if (!Enabled || p?.Map == null) return false;
        return ClassifyRoomAmbience(p.Position, p.Map) == RoomAmbience.Industrial;
    }

    public static bool CanOfferComfort(Pawn partner, Pawn lactating)
    {
        if (!Enabled || partner == null || lactating == null) return false;
        if (partner == lactating || partner.Map != lactating.Map) return false;
        if (!partner.IsIdleOrRecreating()) return false;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(partner, lactating)) return false;
        var milk = lactating.CompMilkCumMilkable();
        if (milk == null) return false;
        int now = Find.TickManager.TicksGame;
        if (milk.lastSocialComfortTick >= 0 && now - milk.lastSocialComfortTick < ComfortCooldownTicks)
            return false;
        float fill = milk.Fullness / Mathf.Max(0.01f, milk.maxFullness);
        bool livestock = MilkCumDefOf.MilkCum_TreatedAsMilkLivestock?.Worker?.CurrentState(lactating).Active == true;
        bool needy = milk.combatStress >= 0.2f || fill >= 0.75f || livestock;
        if (!needy) return false;
        if (!lactating.IsLactating()) return false;
        return IsActivelyNursingOrMilking(lactating) || fill >= 0.75f;
    }

    public static bool IsActivelyNursingOrMilking(Pawn p)
    {
        JobDef d = p?.CurJobDef;
        if (d == null) return false;
        if (d == JobDefOf.Milk || d == MilkCumDefOf.MilkCum_ForcedBreastfeed || d == MilkCumDefOf.MilkCum_ActiveSuckle)
            return true;
        return p.jobs?.curDriver is JobDriver_MilkCumMilk;
    }

    public static void ComfortPartnerFinish(Pawn comforter, Pawn lactating)
    {
        if (!Enabled || comforter == null || lactating == null) return;
        // 不调 CanOfferComfort：接任务后自身非空闲；只校验伴侣关系与泌乳
        if (comforter == lactating || comforter.Map != lactating.Map) return;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(comforter, lactating)) return;
        if (!lactating.IsLactating()) return;
        var milk = lactating.CompMilkCumMilkable();
        if (milk != null)
        {
            milk.lastSocialComfortTick = Find.TickManager.TicksGame;
            milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.12f);
        }
        ApplySoftLetdown(lactating, 0.35f);
        TryGainSocial(comforter, MilkCumDefOf.MilkCum_PartnerComfortedNursing, lactating);
        TryGainSocial(lactating, MilkCumDefOf.MilkCum_PartnerComfortedNursing, comforter);
    }

    public static Pawn TryFindEmergencyWetNurse(Pawn baby, Pawn bioMom)
    {
        if (!Enabled || !MilkCumSettings.allowEmergencyWetNursing) return null;
        if (baby?.Map == null || baby.Destroyed || baby.IsAdult()) return null;
        int now = Find.TickManager.TicksGame;
        if (EmergencyWetNurseLastTick.TryGetValue(baby.thingIDNumber, out int last)
            && now >= last && now - last < EmergencyWetNursePerBabyCooldown)
            return null;
        if (bioMom != null && ChildcareUtility.CanMomBreastfeedBabyNow(bioMom, baby, out _))
            return null;

        Pawn best = null;
        float bestScore = float.MinValue;
        foreach (Pawn p in baby.Map.mapPawns.FreeColonistsSpawned)
        {
            if (p == bioMom || p == baby || !p.IsLactating()) continue;
            if (p.Downed || p.Dead || p.Drafted) continue;
            if (!p.CanReserveAndReach(baby, PathEndMode.ClosestTouch, Danger.Some)) continue;
            if (!ChildcareUtility.CanMomBreastfeedBabyNow(p, baby, out _)) continue;
            if (!p.AllowedToAutoBreastFeed(baby) && !IsKinOrFriendly(bioMom, p, baby)) continue;
            float opinion = bioMom?.relations?.OpinionOf(p) ?? 0f;
            float score = opinion - p.Position.DistanceTo(baby.Position) * 0.5f;
            if (score > bestScore)
            {
                bestScore = score;
                best = p;
            }
        }
        return best;
    }

    public static void MarkEmergencyWetNurseUsed(Pawn baby, Pawn wetNurse, Pawn bioMom)
    {
        if (baby == null) return;
        EmergencyWetNurseLastTick[baby.thingIDNumber] = Find.TickManager.TicksGame;
        TryGainSocial(wetNurse, MilkCumDefOf.MilkCum_EmergencyWetNurse, bioMom ?? baby);
        if (bioMom != null && !bioMom.Dead && bioMom.needs?.mood != null)
            TryGainSocial(bioMom, MilkCumDefOf.MilkCum_EmergencyWetNurse, wetNurse);
    }

    static bool IsKinOrFriendly(Pawn bioMom, Pawn candidate, Pawn baby)
    {
        if (candidate.CompMilkCumMilkable()?.allowedSucklers?.Contains(baby) == true) return true;
        if (bioMom?.relations == null) return false;
        if (bioMom.relations.OpinionOf(candidate) >= -10) return true;
        return bioMom.relations.DirectRelationExists(PawnRelationDefOf.Sibling, candidate)
            || bioMom.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, candidate)
            || bioMom.relations.DirectRelationExists(PawnRelationDefOf.Parent, candidate)
            || LovePartnerRelationUtility.LovePartnerRelationExists(bioMom, candidate);
    }

    /// <summary>同房 ≥2 名泌乳者同时在哺乳/吸奶/自挤 → 育儿交流记忆（冷却）。</summary>
    public static void TryMomTeaChatOnActivity(Pawn actor)
    {
        if (!Enabled || actor?.Map == null || !actor.IsLactating()) return;
        int now = Find.TickManager.TicksGame;
        if (_mapTeaMapId == actor.Map.uniqueID && _mapTeaLastTick >= 0
            && now >= _mapTeaLastTick && now - _mapTeaLastTick < TeaGatherCooldownTicks)
            return;
        Room room = actor.GetRoom();
        if (room == null || room.PsychologicallyOutdoors) return;

        var peers = new List<Pawn>();
        foreach (Pawn p in actor.Map.mapPawns.FreeColonistsSpawned)
        {
            if (!p.IsLactating() || p.GetRoom() != room) continue;
            if (p == actor || IsActivelyNursingOrMilking(p))
                peers.Add(p);
        }
        if (peers.Count < 2) return;

        _mapTeaMapId = actor.Map.uniqueID;
        _mapTeaLastTick = now;
        for (int i = 0; i < peers.Count; i++)
        {
            TryGain(peers[i], MilkCumDefOf.MilkCum_MomTeaChat);
            var milk = peers[i].CompMilkCumMilkable();
            if (milk != null)
                milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.04f);
        }
    }

    public static bool NeedsBreastCare(Pawn subject)
    {
        if (!Enabled || subject == null || !subject.IsLactating()) return false;
        var milk = subject.CompMilkCumMilkable();
        if (milk == null) return false;
        int now = Find.TickManager.TicksGame;
        if (milk.lastBreastCareTick >= 0 && now - milk.lastBreastCareTick < BreastCareCooldownTicks)
            return false;
        var lact = subject.LactatingHediffComp();
        float crit = lact?.GetEffectiveInflammationCrit() ?? 1f;
        bool inflamed = lact != null && lact.CurrentInflammation >= crit * 0.35f;
        bool mildMastitis = false;
        if (MilkCumDefOf.MilkCum_Mastitis != null && subject.health?.hediffSet != null)
        {
            var hediffs = subject.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i].def == MilkCumDefOf.MilkCum_Mastitis && hediffs[i].Severity < 0.55f)
                {
                    mildMastitis = true;
                    break;
                }
            }
        }
        return inflamed || mildMastitis;
    }

    public static bool CanSelfBreastCare(Pawn pawn)
        => NeedsBreastCare(pawn) && pawn.IsIdleOrRecreating();

    public static void BreastCareFinish(Pawn caregiver, Pawn subject)
    {
        if (!Enabled || subject == null) return;
        var milk = subject.CompMilkCumMilkable();
        if (milk != null)
        {
            milk.lastBreastCareTick = Find.TickManager.TicksGame;
            milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.08f);
            // 安全排出少量淤积：不产出可食用奶
            float waste = Mathf.Min(0.2f, milk.Fullness);
            if (waste > 0f)
                milk.DrainForConsume(waste, countAsEmptying: false);
        }
        if (MilkCumSettings.enableInflammationModel)
            subject.LactatingHediffComp()?.ReduceInflammation(0.12f);
        if (MilkCumDefOf.MilkCum_Mastitis != null && subject.health?.hediffSet != null)
        {
            var hediffs = subject.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff mastitis = hediffs[i];
                if (mastitis.def != MilkCumDefOf.MilkCum_Mastitis || mastitis.Severity >= 0.55f) continue;
                mastitis.Severity = Mathf.Max(0f, mastitis.Severity - 0.2f);
                if (mastitis.Severity <= 0.01f)
                    subject.health.RemoveHediff(mastitis);
            }
            milk?.PruneMastitisInflamedSides();
        }
        ApplySoftLetdown(subject, 0.25f);
        TryGain(subject, MilkCumDefOf.MilkCum_BreastCareRelief);
        if (caregiver != null && caregiver != subject)
        {
            TryGain(caregiver, MilkCumDefOf.MilkCum_BreastCareRelief);
            if (LovePartnerRelationUtility.LovePartnerRelationExists(caregiver, subject))
            {
                TryGainSocial(caregiver, MilkCumDefOf.MilkCum_BreastCarePartner, subject);
                TryGainSocial(subject, MilkCumDefOf.MilkCum_BreastCarePartner, caregiver);
            }
        }
    }

    /// <summary>饮用/亲喂结算认奶：连续同产主 → 熟悉；更换 → 轻度挑食。</summary>
    public static void NotifyMilkConsumed(Pawn consumer, Pawn producer)
    {
        if (!Enabled || consumer == null || producer == null || consumer == producer) return;
        var gc = MilkCum.Milk.World.GameComponent_MilkFlavorMemory.Get();
        if (gc == null) return;
        int day = GenDate.DaysPassed;
        var e = gc.GetOrCreate(consumer.thingIDNumber);
        if (e.producerId == producer.thingIDNumber)
        {
            if (e.lastAbsDay >= 0 && day > e.lastAbsDay)
                e.streakDays += day - e.lastAbsDay;
            else if (e.lastAbsDay < 0)
                e.streakDays = 1;
            e.lastAbsDay = day;
            if (e.streakDays >= 2)
                TryGain(consumer, MilkCumDefOf.MilkCum_MilkFlavorFamiliar);
        }
        else
        {
            bool hadFamiliar = e.producerId >= 0 && e.streakDays >= 2;
            e.producerId = producer.thingIDNumber;
            e.streakDays = 1;
            e.lastAbsDay = day;
            if (hadFamiliar)
                TryGain(consumer, MilkCumDefOf.MilkCum_MilkFlavorUnfamiliar);
        }
    }

    public static bool IsRefusingMilking(Pawn p)
        => p?.MentalStateDef == MilkCumDefOf.MilkCum_RefuseMilking;

    public static bool IsUncontrolledVenting(Pawn p)
        => p?.MentalStateDef == MilkCumDefOf.MilkCum_UncontrolledVent;

    public static void RecordNursingBond(Pawn feeder, Pawn baby)
    {
        if (!Enabled || feeder == null || baby == null) return;
        var milk = feeder.CompMilkCumMilkable();
        if (milk == null) return;
        var gc = MilkCum.Milk.World.GameComponent_MilkFlavorMemory.Get();
        if (gc == null) return;
        int add = ClassifyRoomAmbience(feeder.Position, feeder.Map) == RoomAmbience.Cozy ? 2 : 1;
        // 按 (feeder, baby) 持久累计，轮流喂双胞胎不互相清零
        int points = gc.AddNursingBondPoints(feeder, baby, add);
        // Thought 单槽只挂主依恋；Comp 字段同步展示主依恋
        if (gc.IsPrimaryNursingBond(feeder, baby))
        {
            milk.nursingBondPartnerId = baby.thingIDNumber;
            milk.nursingBondPoints = points;
            int stage = points >= 15 ? 2 : points >= 8 ? 1 : points >= 3 ? 0 : -1;
            if (stage < 0 || MilkCumDefOf.MilkCum_NursingAttachment == null) return;
            GainAttachment(feeder, baby, stage);
            GainAttachment(baby, feeder, stage);
        }
    }

    /// <summary>
    /// 哺乳伦理尴尬（双方）：姻亲/远亲；成年乳母关系；未经授权的成人吸奶/饮用。
    /// 成人直系/同胞：勾了对应名单（吸奶/吃制品）则不尴尬。牧场戒律 / 伴侣 / 未成年直系养育豁免。
    /// </summary>
    public static bool TryMilkEthicsAwkward(Pawn producer, Pawn other, bool isSuckle)
    {
        if (!Enabled || producer == null || other == null || producer == other) return false;
        if (IdeoCompat.HasPrecept(producer, "MilkCum_Milking_RanchUtility")
            || IdeoCompat.HasPrecept(other, "MilkCum_Milking_RanchUtility"))
            return false;
        if (LovePartnerRelationUtility.LovePartnerRelationExists(producer, other))
            return false;

        bool otherAdult = other.IsAdult();
        bool producerAdult = producer.IsAdult();
        // 未成年 ↔ 生父母：正常养育，不尴尬
        if (IsParentChildRelation(producer, other) && (!otherAdult || !producerAdult))
            return false;

        bool awkward = ChineseKinshipHelper.IsInLawOrExtendedKin(producer, other);

        // 成人直系/同胞：名单授权则视为知情同意，不尴尬；未授权则尴尬
        if (!awkward && producerAdult && otherAdult
            && (IsParentChildRelation(producer, other) || IsSiblingRelation(producer, other)))
        {
            bool authorized = isSuckle
                ? MilkPermissionExtensions.IsAllowedSuckler(producer, other)
                : producer.CompMilkCumMilkable()?.allowedConsumers?.Contains(other) == true;
            if (!authorized) awkward = true;
        }

        // 乳母关系且「被哺方」已成年
        if (!awkward)
        {
            var gc = MilkCum.Milk.World.GameComponent_MilkFlavorMemory.Get();
            if (gc != null)
            {
                if (otherAdult && gc.IsWetNurseOf(producer, other)) awkward = true;
                if (producerAdult && gc.IsWetNurseOf(other, producer)) awkward = true;
            }
        }

        // 未经授权的成人吸奶（饮用制品：非直系未授权走陌生人羞耻，不在此叠）
        if (!awkward && isSuckle && otherAdult && !MilkPermissionExtensions.IsAllowedSuckler(producer, other))
            awkward = true;

        if (!awkward || MilkCumDefOf.MilkCum_KinshipMilkAwkward == null) return false;
        GainEthicsAwkward(producer, other);
        GainEthicsAwkward(other, producer);
        return true;
    }

    static void GainEthicsAwkward(Pawn self, Pawn other)
    {
        if (self?.needs?.mood?.thoughts?.memories == null || other == null) return;
        if (!self.RaceProps.Humanlike) return;
        if (self.health?.capacities != null && !self.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness))
            return;
        self.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_KinshipMilkAwkward, other);
    }

    static bool IsParentChildRelation(Pawn a, Pawn b)
    {
        if (a?.relations == null || b?.relations == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Parent, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Child, b)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Parent, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Child, a);
    }

    static bool IsSiblingRelation(Pawn a, Pawn b)
    {
        if (a?.relations == null || b?.relations == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Sibling, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, b)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Sibling, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, a);
    }

    static void GainAttachment(Pawn self, Pawn other, int stage)
    {
        if (self?.needs?.mood?.thoughts?.memories == null || MilkCumDefOf.MilkCum_NursingAttachment == null) return;
        var memories = self.needs.mood.thoughts.memories;
        var existing = memories.GetFirstMemoryOfDef(MilkCumDefOf.MilkCum_NursingAttachment) as Thought_MemorySocial;
        if (existing != null)
        {
            if (existing.otherPawn == other)
            {
                if (existing.CurStageIndex < stage)
                    existing.SetForcedStage(stage);
                return;
            }
            // 主依恋易主：换掉单槽旧对象
            memories.RemoveMemory(existing);
        }
        var thought = (Thought_MemorySocial)ThoughtMaker.MakeThought(MilkCumDefOf.MilkCum_NursingAttachment);
        thought.SetForcedStage(stage);
        memories.TryGainMemory(thought, other);
    }

    public static bool IsInLactationDistress(Pawn p)
        => IsRefusingMilking(p) || IsUncontrolledVenting(p)
            || p?.MentalStateDef == MilkCumDefOf.MilkCum_LactationDistress;

    static void ApplySoftLetdown(Pawn p, float mult)
    {
        var entries = p?.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;
        var keys = new List<string>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            keys.Add(entries[i].Key);
        p.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(keys, mult);
    }

    static void TryGain(Pawn p, ThoughtDef def)
    {
        if (p?.needs?.mood?.thoughts?.memories == null || def == null) return;
        p.needs.mood.thoughts.memories.TryGainMemory(def);
    }

    static void TryGainSocial(Pawn p, ThoughtDef def, Pawn other)
    {
        if (p?.needs?.mood?.thoughts?.memories == null || def == null || other == null) return;
        p.needs.mood.thoughts.memories.TryGainMemory(def, other);
    }
}
