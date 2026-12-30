using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;
public class JobDriver_BodyFluidMilk : JobDriver_Milk
{
    static readonly List<BreastPoolEntry> WorkTotalPoolScratch = new(8);

    private float gatherProgress;
    // OPT-05：AnimalGatherSpeed 每 120 tick 刷新一次，避免 tickAction 每 tick 查属性链。
    private float gatherSpeedCache;
    private int gatherSpeedTick = -1;
    /// <summary>按容量量化：本次挤奶所需工作量，由 MilkAmount 与池满度计算。</summary>
    private float workTotal = 400f;
    private Sustainer milkSustainer;
    private int chestDropSessionTick;
    public Pawn Target => job.GetTarget(TargetIndex.A).Thing as Pawn;
    public Building_Milking MilkBuilding => job.GetTarget(TargetIndex.B).Thing as Building_Milking;
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref gatherProgress, "gatherProgress");
        Scribe_Values.Look(ref workTotal, "workTotal", 400f);
    }

    protected override CompHasGatherableBodyResource GetComp(Pawn animal)
    {
        return animal.Comp_BodyFluidMilkable();
    }

    /// <summary>按容量量化：工作量 = 基准 × (1 + 容量系数×(MilkAmount-1)) × (0.5+0.5×池满度)，有上下限。</summary>
    private float GetWorkTotal()
    {
        Comp_BodyFluidMilkable comp = Target?.Comp_BodyFluidMilkable();
        if (comp == null || comp.UseVanillaAnimalTrack)
            return comp?.UseVanillaAnimalTrack == true ? 400f : BodyFluidSettings.milkingWorkTotalBase;
        float milkAmt = Target.MilkAmount();
        float capMult = Mathf.Clamp(1f + BodyFluidSettings.milkingCapacityFactor * (milkAmt - 1f), 0.5f, 2.5f);
        float fullMult = 0.5f + 0.5f * Mathf.Clamp01(comp.GetMilkingWorkSideFullnessRatio());
        // Udder 等 GatherSpeedMult：缩短工时（牧场机挤手感）
        Target.GetBreastPoolEntries(WorkTotalPoolScratch);
        float speed = Mathf.Clamp(
            BodyFluid.RJW.RJWBreastTypeProfile.AggregateGatherSpeedMult(WorkTotalPoolScratch),
            0.5f, 2.5f);
        return BodyFluidSettings.milkingWorkTotalBase * capMult * fullMult / speed;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return base.TryMakePreToilReservations(errorOnFailed)
            && (MilkBuilding == null
            || pawn.Reserve(MilkBuilding, job, 1, -1, null, errorOnFailed));
    }
    protected override IEnumerable<Toil> MakeNewToils()
    {
        bool isEntity = Target != null && Target.IsEntity;
        SetupMilkingFailConditions(isEntity);
        bool isMilkingSelf = this.pawn == Target;
        bool useMachineCell = MilkBuilding != null && isMilkingSelf;
        Toil wait = new();
        foreach (Toil approach in MakeApproachToils(isEntity, isMilkingSelf, useMachineCell, wait))
            yield return approach;
        if (!isMilkingSelf && MilkBuilding != null && MilkBuilding.def == BodyFluidDefOf.BodyFluid_AnimalMilkingStation
            && Target != null && !Target.RaceProps.Humanlike && !Target.IsEntity)
        {
            foreach (Toil lead in MakeAnimalStationLeadToils())
                yield return lead;
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch, true);
        }
        if (Target?.Comp_BodyFluidMilkable()?.UseVanillaAnimalTrack != true)
        {
            this.FailOn(() => !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, Target, BodyFluid.Data.UnifiedBodyPort.Breasts, out _));
            foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, Target, BodyFluid.Data.UnifiedBodyPort.Breasts, this))
                yield return prep;
        }
        yield return MakeMilkingWaitToil(isEntity, useMachineCell, wait);
    }

    void SetupMilkingFailConditions(bool isEntity)
    {
        if (isEntity)
        {
            this.AddFailCondition(() => Target == null || Target.Destroyed || !Target.IsOnHoldingPlatform);
            this.AddFailCondition(() =>
            {
                Thing platform = Target?.ParentHolder as Thing;
                return platform == null || platform.Destroyed || !platform.Spawned || platform.IsForbidden(pawn);
            });
        }
        else
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        }
        this.AddFinishAction(delegate { DropTargetRopeIfHeld(); });
        this.FailOn(() => MilkBuilding != null && (MilkBuilding.Destroyed || !MilkBuilding.Spawned || MilkBuilding.IsForbidden(pawn)));
        this.FailOn(() =>
        {
            if (MilkBuilding == null || Target == null) return false;
            bool animalStation = MilkBuilding.def == BodyFluidDefOf.BodyFluid_AnimalMilkingStation;
            return Target.RaceProps.Humanlike == animalStation;
        });
    }

    IEnumerable<Toil> MakeApproachToils(bool isEntity, bool isMilkingSelf, bool useMachineCell, Toil wait)
    {
        if (useMachineCell)
        {
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.OnCell, true);
            wait.initAction = delegate
            {
                wait.actor.pather.StopDead();
                workTotal = GetWorkTotal();
            };
        }
        else if (!isMilkingSelf)
        {
            if (isEntity)
            {
                Thing platform = Target?.ParentHolder as Thing;
                if (platform != null)
                    yield return Toils_Goto.GotoCell(platform.Position, PathEndMode.Touch);
                else
                    yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch, true);
            }
            else
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch, true);
            wait.initAction = delegate
            {
                wait.actor.pather.StopDead();
                if (!isEntity)
                    PawnUtility.ForceWait(Target, 15000, null, true, true);
                workTotal = GetWorkTotal();
            };
        }
        else
        {
            LocalTargetInfo privacyCell = job.GetTarget(TargetIndex.B);
            if (privacyCell.IsValid && !privacyCell.HasThing)
                yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            wait.initAction = delegate { workTotal = GetWorkTotal(); };
        }
    }

    Toil MakeMilkingWaitToil(bool isEntity, bool useMachineCell, Toil wait)
    {
        wait.WithEffect(BodyFluidDefOf.BodyFluid_Milk, useMachineCell ? TargetIndex.B : TargetIndex.A);
        wait.tickAction = delegate
        {
            Pawn actor = wait.actor;
            actor.skills?.Learn(SkillDefOf.Animals, 0.13f);
            if (Target != null && Target.IsHashIntervalTick(60))
                PrivacyPleaseCompat.CheckMilkingPrivacy(Target);
            if (MilkBuilding != null && !MilkBuilding.IsPoweredOrManual)
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (now / 120 != gatherSpeedTick)
            {
                gatherSpeedTick = now / 120;
                gatherSpeedCache = actor.GetStatValue(StatDefOf.AnimalGatherSpeed) * BodyFluid.Compat.IdeoCompat.MilkerSpeedMultiplier(actor);
                // 双池玩法 4：进入撑大区（Fullness > maxFullness）时高压快挤 +20% 速度
                var milkCompSpeed = Target?.Comp_BodyFluidMilkable();
                if (milkCompSpeed != null && milkCompSpeed.maxFullness > 0.01f && milkCompSpeed.Fullness > milkCompSpeed.maxFullness)
                    gatherSpeedCache *= 1.20f;
                if (Target != null)
                    gatherSpeedCache *= BodyFluid.Compat.RjwGenesCompat.OrgasmRushDrainFactor(Target);
            }
            gatherProgress += gatherSpeedCache + (MilkBuilding?.SpeedOffset() ?? 0f);
            if (MilkBuilding != null && (MilkBuilding.def == BodyFluidDefOf.BodyFluid_MilkingPump
                || MilkBuilding.def == BodyFluidDefOf.BodyFluid_MilkingElectric
                || MilkBuilding.def == BodyFluidDefOf.BodyFluid_AnimalMilkingStation))
                MilkBuilding.SyncMilkingVisual(Target, gatherProgress, workTotal);
            if (!(gatherProgress >= workTotal))
            {
                chestDropSessionTick++;
                if (Target != null)
                    MilkingChestDropVisualHelper.TryTickSession(Target, chestDropSessionTick);
                if (MilkBuilding != null)
                {
                    if (this.milkSustainer == null || this.milkSustainer.Ended)
                    {
                        // BUG-13：删除永远为真的空判断与冗余回退（此块已保证 MilkBuilding != null）。
                        Thing soundTarget = MilkBuilding;
                        if (soundTarget != null)
                            this.milkSustainer = SoundDefOf.Recipe_Surgery.TrySpawnSustainer(SoundInfo.InMap(soundTarget, MaintenanceType.None));
                    }
                    this.milkSustainer?.Maintain();
                }
                return;
            }
            if (Target == null || Target.Destroyed)
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            Target.Comp_BodyFluidMilkable()?.Gathered(pawn);
            actor.jobs.EndCurrentJob(JobCondition.Succeeded);
        };
        wait.AddFinishAction(delegate
        {
            MilkBuilding?.ClearMilkingVisual();
            this.milkSustainer?.End();
            if (Target?.CurJobDef == JobDefOf.Wait_MaintainPosture)
            {
                Target.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        });
        if (!isEntity)
        {
            wait.FailOnDespawnedOrNull(TargetIndex.A);
            // 他人挤奶始终贴身；自挤上机时在台上，仍要求能 Touch 自己（原逻辑）
            wait.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        }
        wait.AddEndCondition(delegate
        {
            if (Target == null || Target.Destroyed) return JobCondition.Incompletable;
            Comp_BodyFluidMilkable comp = Target.Comp_BodyFluidMilkable();
            if (comp != null)
            {
                if (job.playerForced)
                {
                    if (comp.IsActiveNow && (comp.UseVanillaAnimalTrack ? comp.Fullness > 0.001f : comp.TotalPoolEquivalent() > 0.001f))
                        return JobCondition.Ongoing;
                }
                else if (comp.ActiveAndFull)
                {
                    return JobCondition.Ongoing;
                }
            }

            return JobCondition.Incompletable;
        });
        wait.defaultCompleteMode = ToilCompleteMode.Never;
        wait.WithProgressBar(useMachineCell ? TargetIndex.B : TargetIndex.A, () => this.gatherProgress / workTotal);
        wait.activeSkill = () => SkillDefOf.Animals;
        return wait;
    }

    IEnumerable<Toil> MakeAnimalStationLeadToils()
    {
        Toil attachOrFallback = ToilMaker.MakeToil("AttachRopeOrFallbackToInPlace");
        attachOrFallback.initAction = () =>
        {
            if (AnimalBesideStation())
            {
                job.SetTarget(TargetIndex.C, LocalTargetInfo.Invalid);
                return;
            }
            if (CanUseVanillaRopeToStation(out IntVec3 standCell))
            {
                job.SetTarget(TargetIndex.C, standCell);
                pawn.roping.RopePawn(Target);
            }
            else
            {
                FallbackToInPlaceMilking();
            }
        };
        attachOrFallback.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return attachOrFallback;

        Toil lead = ToilMaker.MakeToil("LeadAnimalToMilkingStation");
        lead.initAction = () =>
        {
            if (AnimalBesideStation() || MilkBuilding == null || !job.targetC.IsValid
                || pawn?.roping == null || !pawn.roping.Ropees.Contains(Target))
            {
                lead.actor.jobs.curDriver.ReadyForNextToil();
                return;
            }
            lead.actor.pather.StartPath(job.targetC.Cell, PathEndMode.OnCell);
        };
        lead.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        lead.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        lead.FailOn(() => MilkBuilding != null && (MilkBuilding.Destroyed || !MilkBuilding.Spawned || MilkBuilding.IsForbidden(pawn)));
        yield return lead;

        int arriveWaitTicks = 0;
        Toil waitArrive = ToilMaker.MakeToil("WaitRopedAnimalArriveAndUnrope");
        waitArrive.initAction = () =>
        {
            arriveWaitTicks = 0;
            if (MilkBuilding == null || !job.targetC.IsValid)
                waitArrive.actor.jobs.curDriver.ReadyForNextToil();
        };
        waitArrive.tickAction = () =>
        {
            if (AnimalBesideStation())
            {
                DropTargetRopeIfHeld();
                waitArrive.actor.jobs.curDriver.ReadyForNextToil();
                return;
            }
            arriveWaitTicks++;
            if (arriveWaitTicks > 400 || Target == null || Target.Downed || Target.Dead
                || pawn?.roping == null || !pawn.roping.Ropees.Contains(Target))
            {
                DropTargetRopeIfHeld();
                if (!AnimalBesideStation())
                    FallbackToInPlaceMilking();
                waitArrive.actor.jobs.curDriver.ReadyForNextToil();
            }
        };
        waitArrive.defaultCompleteMode = ToilCompleteMode.Never;
        yield return waitArrive;
    }

    bool CanUseVanillaRopeToStation(out IntVec3 standCell)
    {
        standCell = IntVec3.Invalid;
        if (Target == null || MilkBuilding == null || Target.Downed || Target.Dead) return false;
        if (pawn?.roping == null || Target.roping == null) return false;
        if (!AnimalPenUtility.NeedsToBeManagedByRope(Target)) return false;
        if (!TryFindStationStandCell(out standCell)) return false;
        return pawn.CanReach(standCell, PathEndMode.OnCell, Danger.Deadly);
    }

    void FallbackToInPlaceMilking()
    {
        DropTargetRopeIfHeld();
        if (MilkBuilding != null)
            pawn?.Map?.reservationManager?.Release(MilkBuilding, pawn, job);
        job.SetTarget(TargetIndex.B, LocalTargetInfo.Invalid);
        job.SetTarget(TargetIndex.C, LocalTargetInfo.Invalid);
    }

    void DropTargetRopeIfHeld()
    {
        if (Target == null || pawn?.roping == null) return;
        if (pawn.roping.Ropees.Contains(Target))
            pawn.roping.DropRope(Target);
    }

    bool AnimalBesideStation()
    {
        if (Target == null || MilkBuilding == null || !Target.Spawned) return false;
        return MilkBuilding.OccupiedRect().ExpandedBy(1).Contains(Target.Position);
    }

    bool TryFindStationStandCell(out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        if (Target?.Map == null || MilkBuilding == null) return false;
        Map map = Target.Map;
        float best = float.MaxValue;
        foreach (IntVec3 c in GenAdj.CellsAdjacent8Way(MilkBuilding))
        {
            if (!c.InBounds(map) || !c.Standable(map)) continue;
            if (c.IsForbidden(Target) || !Target.CanReach(c, PathEndMode.OnCell, Danger.Deadly)) continue;
            Pawn occupant = c.GetFirstPawn(map);
            if (occupant != null && occupant != Target) continue;
            float dist = c.DistanceToSquared(Target.Position);
            if (dist >= best) continue;
            best = dist;
            cell = c;
        }
        return cell.IsValid;
    }
}
