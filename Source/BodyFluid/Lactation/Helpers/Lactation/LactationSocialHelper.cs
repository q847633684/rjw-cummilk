using System.Collections.Generic;
using System.Linq;
using BodyFluid.Compat;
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

/// <summary>
/// Batch 2：房间氛围 / 伴侣陪护 / 紧急代哺 / 茶话会 / 乳腺照护 / 依恋。见 记忆库/逻辑.md §12.15。
/// </summary>
public static class LactationSocialHelper
{
    static readonly List<BreastPoolEntry> SocialPoolScratch = new(8);

    public enum RoomAmbience : byte { None = 0, Cozy = 1, Industrial = 2 }

    const int AmbienceCacheTicks = 120;
    const int ComfortCooldownTicks = 6000;
    const int PartnerEmptyAssistCooldownTicks = 9000;
    const int BreastCareCooldownTicks = 8000;
    const int TeaGatherCooldownTicks = 120000;
    const int EmergencyWetNursePerBabyCooldown = 60000;

    static readonly Dictionary<(int mapId, int roomId), (int tick, RoomAmbience amb)> RoomCache = new();
    /// <summary>记录上次触发 tick；用 now - last 判断冷却，避免读档 TicksGame 回退锁死。</summary>
    static readonly Dictionary<int, int> EmergencyWetNurseLastTick = new();
    static int _mapTeaLastTick = -1;
    static int _mapTeaMapId = -1;

    public static bool Enabled => BodyFluidSettings.enableLactationSocial;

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
            if (BodyFluidSettings.enableInflammationModel)
                subject.LactatingHediffComp()?.ReduceInflammation(0.01f);
            TryGain(subject, BodyFluidDefOf.BodyFluid_CozyNursingAmbience);
        }
        else if (amb == RoomAmbience.Industrial && !ExemptsLivestockShame(subject))
        {
            TryGain(subject, BodyFluidDefOf.BodyFluid_IndustrialMilkingShame);
        }
    }

    public static void NotifyBreastfeedAmbience(Pawn feeder)
    {
        if (!Enabled || feeder?.Map == null) return;
        if (ClassifyRoomAmbience(feeder.Position, feeder.Map) == RoomAmbience.Cozy)
        {
            if (BodyFluidSettings.enableInflammationModel)
                feeder.LactatingHediffComp()?.ReduceInflammation(0.01f);
            TryGain(feeder, BodyFluidDefOf.BodyFluid_CozyNursingAmbience);
        }
    }

    public static bool ExemptsLivestockShame(Pawn p)
    {
        if (p?.story?.traits == null) return false;
        TraitDef masochist = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
        if (masochist != null && p.story.traits.HasTrait(masochist)) return true;
        return IdeoCompat.HasPrecept(p, "BodyFluid_Milking_RanchUtility");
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
        var milk = lactating.Comp_BodyFluidMilkable();
        if (milk == null) return false;
        int now = Find.TickManager.TicksGame;
        if (milk.lastSocialComfortTick >= 0 && now - milk.lastSocialComfortTick < ComfortCooldownTicks)
            return false;
        if (!lactating.IsLactating()) return false;
        float fill = milk.Fullness / Mathf.Max(0.01f, milk.maxFullness);
        bool livestock = BodyFluidDefOf.BodyFluid_TreatedAsMilkLivestock?.Worker?.CurrentState(lactating).Active == true;
        bool needy = milk.combatStress >= 0.2f || fill >= 0.75f || livestock;
        if (!needy) return false;
        return IsActivelyNursingOrMilking(lactating) || fill >= 0.75f;
    }

    /// <summary>泌乳者去安抚低心情伴侣（与 CanOfferComfort 正向对偶）。</summary>
    public static bool CanOfferReverseComfort(Pawn lactating, Pawn partner)
    {
        if (!Enabled || lactating == null || partner == null) return false;
        if (lactating == partner || lactating.Map != partner.Map) return false;
        if (!lactating.IsIdleOrRecreating() || !lactating.IsLactating()) return false;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(lactating, partner)) return false;
        var milk = lactating.Comp_BodyFluidMilkable();
        if (milk == null) return false;
        int now = Find.TickManager.TicksGame;
        if (milk.lastSocialComfortTick >= 0 && now - milk.lastSocialComfortTick < ComfortCooldownTicks)
            return false;
        return (partner.needs?.mood?.CurLevelPercentage ?? 1f) < 0.25f;
    }

    public static bool IsActivelyNursingOrMilking(Pawn p)
    {
        JobDef d = p?.CurJobDef;
        if (d == null) return false;
        if (d == JobDefOf.Milk || d == BodyFluidDefOf.BodyFluid_ForcedBreastfeed || d == BodyFluidDefOf.BodyFluid_ActiveSuckle)
            return true;
        return p.jobs?.curDriver is JobDriver_BodyFluidMilk;
    }

    public static void ComfortPartnerFinish(Pawn actor, Pawn target)
    {
        if (!Enabled || actor == null || target == null) return;
        if (actor == target || actor.Map != target.Map) return;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(actor, target)) return;
        Pawn lactating = actor.IsLactating() ? actor : (target.IsLactating() ? target : null);
        if (lactating == null) return;
        Pawn other = lactating == actor ? target : actor;
        var milk = lactating.Comp_BodyFluidMilkable();
        if (milk != null)
        {
            milk.lastSocialComfortTick = Find.TickManager.TicksGame;
            milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.12f);
            var careKeys = ResolveCareTargetSides(milk);
            if (careKeys.Count > 0)
            {
                milk.ApplyClogRelief(careKeys, durationTicks: 7500);
                ApplySoftLetdownOnKeys(lactating, careKeys, 0.4f);
            }
            else
                ApplySoftLetdown(lactating, 0.4f);
        }
        else
            ApplySoftLetdown(lactating, 0.4f);
        if (BodyFluidSettings.enableInflammationModel)
            lactating.LactatingHediffComp()?.ReduceInflammation(0.05f);
        TryGainSocial(actor, BodyFluidDefOf.BodyFluid_PartnerComfortedNursing, other);
        TryGainSocial(other, BodyFluidDefOf.BodyFluid_PartnerComfortedNursing, actor);
    }

    /// <summary>空闲伴侣协助胀满产主排奶（真扣池）。留婴儿奶：名单有饿婴时保留约 0.5。</summary>
    public static bool CanOfferPartnerEmptyAssist(Pawn helper, Pawn lactating)
    {
        if (!Enabled || helper == null || lactating == null || helper == lactating) return false;
        if (helper.RaceProps.Humanlike && !helper.IsAdult()) return false;
        if (lactating.RaceProps.Humanlike && !lactating.IsAdult()) return false;
        if (helper.Map != lactating.Map) return false;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(helper, lactating)) return false;
        if (!lactating.IsLactating() || lactating.Downed || lactating.Drafted) return false;
        if (IsRefusingMilking(lactating)) return false;
        var milk = lactating.Comp_BodyFluidMilkable();
        if (milk == null) return false;
        int now = Find.TickManager.TicksGame;
        if (milk.lastPartnerEmptyAssistTick >= 0 && now - milk.lastPartnerEmptyAssistTick < PartnerEmptyAssistCooldownTicks)
            return false;
        float max = Mathf.Max(0.01f, milk.maxFullness);
        float fill = milk.Fullness;
        bool hungryBaby = BodyFluid.Lactation.JobGiver_ActiveSuckle.HasHungryBabySuckler(lactating);
        float minFill = hungryBaby ? max * 0.85f : max * 0.70f;
        if (milk.InPostDrugWithdrawalWindow)
            minFill = Mathf.Min(minFill, max * 0.55f);
        return fill >= minFill;
    }

    public static void PartnerEmptyAssistFinish(Pawn helper, Pawn lactating)
    {
        if (!Enabled || helper == null || lactating == null) return;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(helper, lactating)) return;
        if (!lactating.IsLactating()) return;
        if (!CanOfferPartnerEmptyAssist(helper, lactating)) return;
        var milk = lactating.Comp_BodyFluidMilkable();
        if (milk == null) return;

        float max = Mathf.Max(0.01f, milk.maxFullness);
        bool hungryBaby = BodyFluid.Lactation.JobGiver_ActiveSuckle.HasHungryBabySuckler(lactating);
        // 与 ActiveSuckle 饿婴门槛对齐：尽量留绝对 0.5 池当量
        float reserve = hungryBaby ? 0.5f : max * 0.12f;
        float want = Mathf.Max(0f, milk.Fullness - reserve);
        want = Mathf.Min(want, milk.Fullness * 0.75f);
        if (want < 0.05f) return;

        LactationPhysiologyHelper.BeginSessionDrain(milk);
        var drainedKeys = new List<string>(4);
        float drained = milk.DrainDualStore(
            want,
            drainedKeys,
            ignoreBreastLock: false,
            wantIsNutrition: false,
            countAsEmptying: true,
            sideOptions: DrainSideOptions.PreferHealthySides());
        float drainRatio = drained / max;
        LactationPhysiologyHelper.NotifyGatherIntensity(milk, MilkingIntensityMode.Gentle, drainRatio);
        LactationPhysiologyHelper.EndSessionDrain(milk);
        if (drained <= 0f) return;

        milk.lastPartnerEmptyAssistTick = Find.TickManager.TicksGame;
        milk.MarkGatheredNow(drainedKeys: drainedKeys);
        if (drainedKeys.Count > 0)
            lactating.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(drainedKeys, 0.85f);
        milk.ApplyClogRelief(drainedKeys.Count > 0 ? drainedKeys : ResolveCareTargetSides(milk), durationTicks: 10000);
        milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.10f);
        if (BodyFluidSettings.enableInflammationModel)
            lactating.LactatingHediffComp()?.ReduceInflammation(0.06f);

        float nutri = drained * MilkNutrition.PerPoolUnit(lactating);
        if (nutri > 0.02f && helper.needs?.food != null)
            helper.needs.food.CurLevel = Mathf.Min(helper.needs.food.MaxLevel, helper.needs.food.CurLevel + nutri);

        TryGainSocial(helper, BodyFluidDefOf.BodyFluid_PartnerEmptyAssistBond, lactating);
        TryGainSocial(lactating, BodyFluidDefOf.BodyFluid_PartnerEmptyAssistBond, helper);
        if (drained >= 0.15f)
            Messages.Message("BodyFluid.PartnerEmptyAssistDone".Translate(helper.LabelShort, lactating.LabelShort),
                new LookTargets(new Thing[] { helper, lactating }), MessageTypeDefOf.PositiveEvent, historical: false);
    }

    /// <summary>囚犯/奴隶长期当奶牛喂殖民地婴儿：双方伦理心情。</summary>
    public static void NotifyDairyWetNurseEthics(Pawn dairy, Pawn baby)
    {
        if (!Enabled || dairy == null || baby == null) return;
        if (!baby.IsBabyForNursing()) return;
        if (!dairy.IsPrisonerOfColony && !dairy.IsSlaveOfColony) return;
        // 只对「殖民地自由婴儿」叠伦理；囚犯子女不算
        if (!baby.IsColonist || baby.IsPrisonerOfColony || baby.IsSlaveOfColony) return;
        // 生母囚犯喂亲生：不算「当奶牛」伦理
        if (baby.GetMother() == dairy) return;
        if (IdeoCompat.HasPrecept(dairy, "BodyFluid_Milking_RanchUtility")
            || IdeoCompat.HasPrecept(baby, "BodyFluid_Milking_RanchUtility"))
            return;

        var gc = BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get();
        int count = gc?.GetNonBioNurseCount(dairy, baby) ?? 0;
        int stage = count >= BodyFluid.Lactation.GameComponent_MilkFlavorMemory.WetNurseThreshold
            || (gc != null && gc.IsWetNurseOf(dairy, baby))
            ? 1 : 0;

        GainStagedSocial(dairy, baby, BodyFluidDefOf.BodyFluid_DairyWetNurseGuilt, stage);

        if (BodyFluidDefOf.BodyFluid_ColonyBabyFedByDairy == null) return;
        void GainObserver(Pawn observer)
        {
            if (observer == null || observer == dairy || observer.Destroyed || observer.Dead) return;
            if (!observer.RaceProps.Humanlike || !observer.IsColonist) return;
            if (observer.IsPrisonerOfColony || observer.IsSlaveOfColony) return;
            if (IdeoCompat.HasPrecept(observer, "BodyFluid_Milking_RanchUtility")) return;
            GainStagedSocial(observer, dairy, BodyFluidDefOf.BodyFluid_ColonyBabyFedByDairy, stage);
        }

        GainObserver(baby.GetMother());
        GainObserver(baby.GetFather());
        if (dairy.Map == null) return;
        Room room = dairy.GetRoom();
        if (room == null) return;
        foreach (Pawn p in dairy.Map.mapPawns.FreeColonistsSpawned)
        {
            if (p.GetRoom() != room) continue;
            if (p == baby.GetMother() || p == baby.GetFather()) continue;
            GainObserver(p);
        }
    }

    /// <summary>社交记忆升档：已有同 other 则 SetForcedStage，否则新建（避免 stackLimit 吞掉 stage）。</summary>
    static void GainStagedSocial(Pawn self, Pawn other, ThoughtDef def, int stage)
    {
        if (self?.needs?.mood?.thoughts?.memories == null || other == null || def == null) return;
        if (!self.RaceProps.Humanlike) return;
        var memories = self.needs.mood.thoughts.memories;
        int maxStage = (def.stages?.Count ?? 1) - 1;
        if (maxStage < 0) maxStage = 0;
        stage = Mathf.Clamp(stage, 0, maxStage);
        var existing = memories.GetFirstMemoryOfDef(def) as Thought_MemorySocial;
        if (existing != null && existing.otherPawn == other)
        {
            if (existing.CurStageIndex < stage)
                existing.SetForcedStage(stage);
            existing.Renew();
            return;
        }
        if (existing != null && existing.otherPawn != other)
            memories.RemoveMemory(existing);
        var thought = (Thought_MemorySocial)ThoughtMaker.MakeThought(def);
        if (thought == null) return;
        thought.SetForcedStage(stage);
        memories.TryGainMemory(thought, other);
    }

    public static Pawn TryFindEmergencyWetNurse(Pawn baby, Pawn bioMom)
    {
        if (!Enabled || !BodyFluidSettings.allowEmergencyWetNursing) return null;
        if (baby?.Map == null || baby.Destroyed || !baby.IsBabyForNursing()) return null;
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
        TryGainSocial(wetNurse, BodyFluidDefOf.BodyFluid_EmergencyWetNurse, bioMom ?? baby);
        if (bioMom != null && !bioMom.Dead && bioMom.needs?.mood != null)
            TryGainSocial(bioMom, BodyFluidDefOf.BodyFluid_EmergencyWetNurse, wetNurse);
    }

    static bool IsKinOrFriendly(Pawn bioMom, Pawn candidate, Pawn baby)
    {
        if (candidate.Comp_BodyFluidMilkable()?.allowedSucklers?.Contains(baby) == true) return true;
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
            TryGain(peers[i], BodyFluidDefOf.BodyFluid_MomTeaChat);
            var milk = peers[i].Comp_BodyFluidMilkable();
            if (milk != null)
                milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.04f);
        }
    }

    public static bool NeedsBreastCare(Pawn subject)
    {
        if (!Enabled || subject == null || !subject.IsLactating()) return false;
        var milk = subject.Comp_BodyFluidMilkable();
        if (milk == null) return false;
        int now = Find.TickManager.TicksGame;
        if (milk.lastBreastCareTick >= 0 && now - milk.lastBreastCareTick < BreastCareCooldownTicks)
            return false;
        var lact = subject.LactatingHediffComp();
        float crit = lact?.GetEffectiveInflammationCrit() ?? 1f;
        bool inflamed = lact != null && lact.CurrentInflammation >= crit * 0.35f;
        bool mildMastitis = false;
        if (BodyFluidDefOf.BodyFluid_Mastitis != null && subject.health?.hediffSet != null)
        {
            var hediffs = subject.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i].def == BodyFluidDefOf.BodyFluid_Mastitis && hediffs[i].Severity < 0.55f)
                {
                    mildMastitis = true;
                    break;
                }
            }
        }
        // 停药大池期 + 偏满：引导护理疏通
        bool withdrawalEngorged = milk.InPostDrugWithdrawalWindow
            && milk.Fullness >= milk.maxFullness * 0.55f;
        bool weirdPressure = ModsConfig.AnomalyActive
            && BodyFluidDefOf.BodyFluid_WeirdMilkPressure != null
            && subject.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_WeirdMilkPressure) == true;
        return inflamed || mildMastitis || withdrawalEngorged || weirdPressure;
    }

    public static bool CanSelfBreastCare(Pawn pawn)
        => NeedsBreastCare(pawn) && pawn.IsIdleOrRecreating();

    public static void BreastCareFinish(Pawn caregiver, Pawn subject)
    {
        if (!Enabled || subject == null) return;
        var milk = subject.Comp_BodyFluidMilkable();
        var careKeys = ResolveCareTargetSides(milk);
        bool hitInflamed = false;
        bool hitFull = careKeys.Count > 0;
        if (milk != null)
        {
            milk.lastBreastCareTick = Find.TickManager.TicksGame;
            milk.combatStress = Mathf.Max(0f, milk.combatStress - 0.08f);
            if (milk.MastitisInflamedSides != null)
            {
                for (int i = 0; i < careKeys.Count; i++)
                {
                    if (milk.MastitisInflamedSides.Contains(careKeys[i]))
                    {
                        hitInflamed = true;
                        break;
                    }
                }
            }
            // 安全排出少量淤积：优先护理目标侧
            float waste = Mathf.Min(0.2f, milk.Fullness);
            if (waste > 0f)
            {
                milk.DrainDualStore(
                    waste,
                    countAsEmptying: false,
                    wantIsNutrition: false,
                    sideOptions: DrainSideOptions.ForManualRelief(careKeys));
            }
            if (hitInflamed)
                milk.ApplyClogRelief(careKeys, durationTicks: 15000); // ~6h
        }
        if (BodyFluidSettings.enableInflammationModel)
            subject.LactatingHediffComp()?.ReduceInflammation(0.12f);
        float mastitisDrop = hitInflamed ? 0.28f : 0.2f;
        if (BodyFluidDefOf.BodyFluid_Mastitis != null && subject.health?.hediffSet != null)
        {
            var hediffs = subject.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff mastitis = hediffs[i];
                if (mastitis.def != BodyFluidDefOf.BodyFluid_Mastitis || mastitis.Severity >= 0.55f) continue;
                if (careKeys.Count > 0 && milk?.MastitisInflamedSides != null && milk.MastitisInflamedSides.Count > 0)
                {
                    // 有炎侧绑定时：只处理仍绑定的轻度炎（部位与集合 prune 后对齐）
                    if (!MilkCareTargetsBoundMastitis(milk, mastitis))
                        continue;
                }
                mastitis.Severity = Mathf.Max(0f, mastitis.Severity - mastitisDrop);
                if (mastitis.Severity <= 0.01f)
                    subject.health.RemoveHediff(mastitis);
            }
            milk?.PruneMastitisInflamedSides();
        }
        ApplySoftLetdownOnKeys(subject, careKeys, hitInflamed ? 0.35f : 0.25f);
        if (ModsConfig.AnomalyActive)
            AnomalyLactationHelper.TryDrainWeirdMilkPressure(subject, caregiver);
        TryGain(subject, BodyFluidDefOf.BodyFluid_BreastCareRelief);
        if (hitInflamed || hitFull)
            Messages.Message("BodyFluid.BreastCareSideRelief".Translate(subject.LabelShort), subject, MessageTypeDefOf.PositiveEvent, historical: false);
        if (caregiver != null && caregiver != subject)
        {
            TryGain(caregiver, BodyFluidDefOf.BodyFluid_BreastCareRelief);
            if (LovePartnerRelationUtility.LovePartnerRelationExists(caregiver, subject))
            {
                TryGainSocial(caregiver, BodyFluidDefOf.BodyFluid_BreastCarePartner, subject);
                TryGainSocial(subject, BodyFluidDefOf.BodyFluid_BreastCarePartner, caregiver);
            }
        }
    }

    /// <summary>护理目标侧：炎侧优先，否则最满一侧（可多对各取最满）。</summary>
    public static List<string> ResolveCareTargetSides(Comp_BodyFluidMilkable milk)
    {
        var result = new List<string>(2);
        Pawn milkPawn = milk?.parent as Pawn;
        if (milkPawn == null) return result;
        milk.PruneMastitisInflamedSides();
        if (milk.MastitisInflamedSides != null && milk.MastitisInflamedSides.Count > 0)
        {
            foreach (string k in milk.MastitisInflamedSides)
            {
                if (!string.IsNullOrEmpty(k))
                    result.Add(k);
            }
            return result;
        }
        milkPawn.GetBreastPoolEntries(SocialPoolScratch);
        var entries = SocialPoolScratch;
        if (entries == null || entries.Count == 0) return result;
        string best = null;
        float bestF = -1f;
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            if (string.IsNullOrEmpty(key)) continue;
            float f = milk.GetFullnessForKey(key);
            if (f > bestF)
            {
                bestF = f;
                best = key;
            }
        }
        if (!string.IsNullOrEmpty(best))
            result.Add(best);
        return result;
    }

    static bool MilkCareTargetsBoundMastitis(Comp_BodyFluidMilkable milk, Hediff mastitis)
    {
        if (milk?.MastitisInflamedSides == null || milk.MastitisInflamedSides.Count == 0)
            return true;
        if (mastitis?.Part == null) return true;
        Pawn milkPawn = milk.parent as Pawn;
        List<BreastPoolEntry> entries = null;
        if (milkPawn != null)
        {
            milkPawn.GetBreastPoolEntries(SocialPoolScratch);
            entries = SocialPoolScratch;
        }
        if (entries == null) return true;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!milk.MastitisInflamedSides.Contains(e.Key)) continue;
            BodyPartRecord part = milkPawn.GetPartForSideKey(e.Key);
            if (part == mastitis.Part) return true;
        }
        return false;
    }

    /// <summary>饮用/亲喂结算认奶：连续同产主 → 熟悉；更换 → 轻度挑食。</summary>
    public static void NotifyMilkConsumed(Pawn consumer, Pawn producer)
    {
        if (!Enabled || consumer == null || producer == null || consumer == producer) return;
        var gc = BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get();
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
                TryGain(consumer, BodyFluidDefOf.BodyFluid_MilkFlavorFamiliar);
        }
        else
        {
            bool hadFamiliar = e.producerId >= 0 && e.streakDays >= 2;
            e.producerId = producer.thingIDNumber;
            e.streakDays = 1;
            e.lastAbsDay = day;
            if (hadFamiliar)
                TryGain(consumer, BodyFluidDefOf.BodyFluid_MilkFlavorUnfamiliar);
        }
    }

    public static bool IsRefusingMilking(Pawn p)
        => p?.MentalStateDef == BodyFluidDefOf.BodyFluid_RefuseMilking;

    public static bool IsUncontrolledVenting(Pawn p)
        => p?.MentalStateDef == BodyFluidDefOf.BodyFluid_UncontrolledVent;

    public static void RecordNursingBond(Pawn feeder, Pawn baby)
    {
        if (!Enabled || feeder == null || baby == null) return;
        var milk = feeder.Comp_BodyFluidMilkable();
        if (milk == null) return;
        var gc = BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get();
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
            if (stage < 0 || BodyFluidDefOf.BodyFluid_NursingAttachment == null) return;
            GainAttachment(feeder, baby, stage);
            GainAttachment(baby, feeder, stage);
        }
    }

    /// <summary>三轴体液伦理行为强度：瓶装奶（轻） / 直接吸吮（中） / 精液潮吹液（重）。</summary>
    public enum FluidEthicsAction
    {
        BottledMilk,
        DirectSuckle,
        BodyFluid
    }

    /// <summary>
    /// 统一三轴（亲属层级 × 文化立场 × 行为强度）体液伦理判定：
    /// 含 ACI 血缘覆写、乳母怀念/家的味道（点子 B）、以及受虐/享乐/冷漠特质反转（点子 D）。
    /// </summary>
    public static bool EvaluateKinshipFluidEthics(Pawn producer, Pawn other, FluidEthicsAction action)
    {
        if (!Enabled || producer == null || other == null || producer == other) return false;
        bool isMilk = action == FluidEthicsAction.BottledMilk;

        // 1. 牧场 / 实用 / 放纵文化或正式伴侣：豁免尴尬
        if (IdeoCompat.IsFluidUtility(producer) || IdeoCompat.IsFluidUtility(other)
            || IdeoCompat.IsFluidHedonistic(producer) || IdeoCompat.IsFluidHedonistic(other))
        {
            if (isMilk && !IdeoCompat.HasPrecept(other, "BodyFluid_Milking_Taboo") && IsFamilyMember(producer, other))
                TryGainNamedSocial(other, "BodyFluid_FamilyTableWarmth", producer);
            return false;
        }
        if (LovePartnerRelationUtility.LovePartnerRelationExists(producer, other))
        {
            if (isMilk && !IdeoCompat.HasPrecept(other, "BodyFluid_Milking_Taboo"))
                TryGainNamedSocial(other, "BodyFluid_FamilyTableWarmth", producer);
            return false;
        }

        // 2. ACI 血缘至上文化 / 特质覆写：认可的血亲共享反加「血脉亲昵」
        if (AciLactationCompat.IsKinshipApprovedByAci(producer, other))
        {
            TryGainNamedSocial(producer, "BodyFluid_KinshipBloodlineIntimacy", other);
            TryGainNamedSocial(other, "BodyFluid_KinshipBloodlineIntimacy", producer);
            return true;
        }

        bool otherAdult = other.IsAdult();
        bool producerAdult = producer.IsAdult();

        // 未成年 ↔ 生父母：正常养育
        if (action != FluidEthicsAction.BodyFluid && IsParentChildRelation(producer, other) && (!otherAdult || !producerAdult))
            return false;

        // 3. 点子 B：乳母 / 乳兄弟姐妹怀念（瓶装奶温暖不尴尬；成年吸吮或体液按轻度越界）
        var gc = BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get();
        bool isMilkKin = gc != null
            && ((otherAdult && gc.IsWetNurseOf(producer, other))
                || (producerAdult && gc.IsWetNurseOf(other, producer))
                || (otherAdult && producerAdult && gc.AreMilkSiblings(producer, other)));
        if (isMilkKin && isMilk)
        {
            TryGainNamedSocial(other, "BodyFluid_WetNurseNostalgia", producer);
            return true;
        }

        bool strong = action != FluidEthicsAction.BottledMilk;

        // 4. 成年直系 / 同胞
        if (producerAdult && otherAdult && (IsParentChildRelation(producer, other) || IsSiblingRelation(producer, other)))
        {
            bool authorized = action == FluidEthicsAction.DirectSuckle
                ? MilkPermissionExtensions.IsAllowedSuckler(producer, other)
                : producer.Comp_BodyFluidMilkable()?.allowedConsumers?.Contains(other) == true;
            if (authorized)
            {
                if (isMilk && !IdeoCompat.HasPrecept(other, "BodyFluid_Milking_Taboo"))
                    TryGainNamedSocial(other, "BodyFluid_FamilyTableWarmth", producer);
                return false;
            }
            ApplyEthicsWithTraitInversion(producer, other, strong);
            ApplyEthicsWithTraitInversion(other, producer, strong);
            return true;
        }

        // 5. 姻亲 / 虚拟姻亲 / 远亲
        if (ChineseKinshipHelper.IsInLawOrExtendedKin(producer, other))
        {
            bool authorized = action == FluidEthicsAction.DirectSuckle
                ? MilkPermissionExtensions.IsAllowedSuckler(producer, other)
                : producer.Comp_BodyFluidMilkable()?.allowedConsumers?.Contains(other) == true;
            if (authorized) return false;
            ApplyEthicsWithTraitInversion(producer, other, strong);
            ApplyEthicsWithTraitInversion(other, producer, strong);
            return true;
        }

        // 6. 成年乳亲直接吸吮/体液
        if (isMilkKin)
        {
            ApplyEthicsWithTraitInversion(producer, other, strong: false);
            ApplyEthicsWithTraitInversion(other, producer, strong: false);
            return true;
        }

        // 7. 未授权成人吸奶
        if (action == FluidEthicsAction.DirectSuckle && otherAdult
            && !MilkPermissionExtensions.IsAllowedSuckler(producer, other)
            && IsFamilyMember(producer, other))
        {
            ApplyEthicsWithTraitInversion(producer, other, strong: true);
            ApplyEthicsWithTraitInversion(other, producer, strong: true);
            return true;
        }

        return false;
    }

    static bool IsFamilyMember(Pawn a, Pawn b)
        => IsParentChildRelation(a, b) || IsSiblingRelation(a, b) || ChineseKinshipHelper.IsInLawOrExtendedKin(a, b);

    /// <summary>点子 D：受虐/心理变态/性欲亢进/享乐戒律把越界尴尬翻转为禁忌刺激。</summary>
    static void ApplyEthicsWithTraitInversion(Pawn self, Pawn other, bool strong)
    {
        if (self?.needs?.mood?.thoughts?.memories == null || other == null) return;
        if (!self.RaceProps.Humanlike) return;
        if (self.health?.capacities != null && !self.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness))
            return;

        if (HasTabooThrillTrait(self))
        {
            TryGainNamedSocial(self, "BodyFluid_KinshipTabooThrill", other);
            return;
        }
        string defName = strong ? "BodyFluid_KinshipFluidAwkwardStrong" : "BodyFluid_KinshipFluidAwkwardMild";
        ThoughtDef t = DefDatabase<ThoughtDef>.GetNamedSilentFail(defName) ?? BodyFluidDefOf.BodyFluid_KinshipMilkAwkward;
        if (t != null)
            self.needs.mood.thoughts.memories.TryGainMemory(t, other);
    }

    static bool HasTabooThrillTrait(Pawn p)
    {
        if (p?.story?.traits == null) return false;
        if (IdeoCompat.IsFluidHedonistic(p)) return true;
        if (TraitDefOf.Psychopath != null && p.story.traits.HasTrait(TraitDefOf.Psychopath)) return true;
        TraitDef masochist = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
        if (masochist != null && p.story.traits.HasTrait(masochist)) return true;
        TraitDef nympho = DefDatabase<TraitDef>.GetNamedSilentFail("Nymphomaniac");
        if (nympho != null && p.story.traits.HasTrait(nympho)) return true;
        return false;
    }

    static void TryGainNamedSocial(Pawn self, string thoughtDefName, Pawn other)
    {
        if (self?.needs?.mood?.thoughts?.memories == null || other == null || !self.RaceProps.Humanlike) return;
        if (self.health?.capacities != null && !self.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness))
            return;
        ThoughtDef def = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtDefName);
        if (def != null)
            self.needs.mood.thoughts.memories.TryGainMemory(def, other);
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
        if (self?.needs?.mood?.thoughts?.memories == null || BodyFluidDefOf.BodyFluid_NursingAttachment == null) return;
        var memories = self.needs.mood.thoughts.memories;
        var existing = memories.GetFirstMemoryOfDef(BodyFluidDefOf.BodyFluid_NursingAttachment) as Thought_MemorySocial;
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
        var thought = (Thought_MemorySocial)ThoughtMaker.MakeThought(BodyFluidDefOf.BodyFluid_NursingAttachment);
        thought.SetForcedStage(stage);
        memories.TryGainMemory(thought, other);
    }

    static void ApplySoftLetdown(Pawn p, float mult)
    {
        List<BreastPoolEntry> entries = null;
        if (p != null)
        {
            p.GetBreastPoolEntries(SocialPoolScratch);
            entries = SocialPoolScratch;
        }
        if (entries == null || entries.Count == 0) return;
        var keys = new List<string>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            keys.Add(entries[i].Key);
        ApplySoftLetdownOnKeys(p, keys, mult);
    }

    static void ApplySoftLetdownOnKeys(Pawn p, List<string> keys, float mult)
    {
        if (p == null || keys == null || keys.Count == 0) return;
        p.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(keys, mult);
    }

    /// <summary>成人吸奶/胸接触扣到炎侧：疼痛 + 少量炎症；不禁止行为。</summary>
    public static void NotifyInflamedSideContact(Pawn subject, ICollection<string> drainedKeys)
    {
        if (subject?.health == null || drainedKeys == null || drainedKeys.Count == 0) return;
        var milk = subject.Comp_BodyFluidMilkable();
        if (milk?.MastitisInflamedSides == null || milk.MastitisInflamedSides.Count == 0) return;
        bool hit = false;
        foreach (string key in drainedKeys)
        {
            if (milk.MastitisInflamedSides.Contains(key))
            {
                hit = true;
                break;
            }
        }
        if (!hit) return;
        if (BodyFluidSettings.enableInflammationModel)
            subject.LactatingHediffComp()?.AddInflammationPulse(0.04f);
        // 轻挫伤作痛感：极低 Severity，挂在胸/胸腔
        BodyPartRecord part = subject.GetBreastOrChestPart();
        HediffDef bruiseDef = DefDatabase<HediffDef>.GetNamedSilentFail("Bruise");
        if (bruiseDef != null && part != null)
        {
            Hediff bruise = HediffMaker.MakeHediff(bruiseDef, subject, part);
            bruise.Severity = 0.08f;
            subject.health.AddHediff(bruise, part);
        }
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
