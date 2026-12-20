using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using MilkCum.Compat;

namespace MilkCum.Milk.Jobs;
public class JobDriver_MilkCumMilk : JobDriver_Milk
{
    private float gatherProgress;
    // OPT-05：AnimalGatherSpeed 每 120 tick 刷新一次，避免 tickAction 每 tick 查属性链。
    private float gatherSpeedCache;
    private int gatherSpeedTick = -1;
    private int animalLeadTicks;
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
        Scribe_Values.Look(ref animalLeadTicks, "animalLeadTicks");
    }

    protected override CompHasGatherableBodyResource GetComp(Pawn animal)
    {
        return animal.CompMilkCumMilkable();
    }

    /// <summary>按容量量化：工作量 = 基准 × (1 + 容量系数×(MilkAmount-1)) × (0.5+0.5×池满度)，有上下限。</summary>
    private float GetWorkTotal()
    {
        CompMilkCumMilkable comp = Target?.CompMilkCumMilkable();
        if (comp == null)
            return MilkCumSettings.milkingWorkTotalBase;
        float milkAmt = Target.MilkAmount();
        float capMult = Mathf.Clamp(1f + MilkCumSettings.milkingCapacityFactor * (milkAmt - 1f), 0.5f, 2.5f);
        float fullMult = 0.5f + 0.5f * Mathf.Clamp01(comp.GetMilkingWorkSideFullnessRatio());
        // Udder 等 GatherSpeedMult：缩短工时（牧场机挤手感）
        float speed = Mathf.Clamp(
            MilkCum.RJW.RJWBreastTypeProfile.AggregateGatherSpeedMult(Target.GetBreastPoolEntries()),
            0.5f, 2.5f);
        return MilkCumSettings.milkingWorkTotalBase * capMult * fullMult / speed;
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
        if (isEntity)
        {
            this.AddFailCondition(() => Target == null || Target.Destroyed || !Target.IsOnHoldingPlatform);
            // 平台拆除/禁用/禁入时中断（平台不是 job target，用 FailCondition）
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
        bool isMilkingSelf = this.pawn == Target;
        // 仅自挤走上机格；他人始终贴身挤（台仍可提供 SpeedOffset，勿隔空 ForceWait）
        bool useMachineCell = MilkBuilding != null && isMilkingSelf;
        if (MilkBuilding != null)
            this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        this.FailOn(() =>
        {
            if (MilkBuilding == null || Target == null) return false;
            bool animalStation = MilkBuilding.def == MilkCumDefOf.MilkCum_AnimalMilkingStation;
            return Target.RaceProps.Humanlike == animalStation;
        });
        Toil wait = new();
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
            // 自挤手挤：TargetB 可为私密格（无 Building）
            LocalTargetInfo privacyCell = job.GetTarget(TargetIndex.B);
            if (privacyCell.IsValid && !privacyCell.HasThing)
                yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            wait.initAction = delegate { workTotal = GetWorkTotal(); };
        }
        if (!isMilkingSelf && MilkBuilding != null && MilkBuilding.def == MilkCumDefOf.MilkCum_AnimalMilkingStation
            && Target != null && !Target.RaceProps.Humanlike && !Target.IsEntity)
        {
            foreach (Toil lead in MakeAnimalStationLeadToils())
                yield return lead;
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch, true);
        }
        this.FailOn(() => BreastAccess.ShouldFail(pawn, Target));
        foreach (Toil prep in BreastAccess.Prepare(pawn, Target, this))
            yield return prep;
        wait.WithEffect(MilkCumDefOf.MilkCum_Milk, useMachineCell ? TargetIndex.B : TargetIndex.A);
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
                gatherSpeedCache = actor.GetStatValue(StatDefOf.AnimalGatherSpeed);
            }
            gatherProgress += gatherSpeedCache + (MilkBuilding?.SpeedOffset() ?? 0f);
            if (MilkBuilding != null && (MilkBuilding.def == MilkCumDefOf.MilkCum_MilkingElectric
                || MilkBuilding.def == MilkCumDefOf.MilkCum_AnimalMilkingStation))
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
            Target.CompMilkCumMilkable()?.Gathered(pawn);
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
        if (MilkBuilding != null)
            wait.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        wait.AddEndCondition(delegate
        {

            if (Target == null || Target.Destroyed) return JobCondition.Incompletable;
            CompMilkCumMilkable comp = Target.CompMilkCumMilkable();
            if (comp != null && comp.ActiveAndFull)
            {
                return JobCondition.Ongoing;
            }

            return JobCondition.Incompletable;
        });
        wait.defaultCompleteMode = ToilCompleteMode.Never;
        wait.WithProgressBar(useMachineCell ? TargetIndex.B : TargetIndex.A, () => this.gatherProgress / workTotal);
        wait.activeSkill = () => SkillDefOf.Animals;
        yield return wait;
    }

    IEnumerable<Toil> MakeAnimalStationLeadToils()
    {
        Toil lead = ToilMaker.MakeToil("BringAnimalToMilkingStation");
        lead.initAction = () =>
        {
            animalLeadTicks = 0;
            if (!TrySendAnimalToStation() && !AnimalBesideStation())
                lead.actor.jobs.EndCurrentJob(JobCondition.Incompletable);
        };
        lead.tickAction = () =>
        {
            animalLeadTicks++;
            if (AnimalBesideStation())
            {
                lead.actor.jobs.curDriver.ReadyForNextToil();
                return;
            }
            if (animalLeadTicks > 2500 || Target == null || Target.Downed || Target.Dead)
            {
                lead.actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            if (animalLeadTicks % 60 == 0 && !TrySendAnimalToStation() && !AnimalBesideStation())
            {
                lead.actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            if (Target != null
                && !lead.actor.Position.AdjacentTo8WayOrInside(Target.Position)
                && (!lead.actor.pather.Moving || lead.actor.pather.Destination.Thing != Target || animalLeadTicks % 30 == 0))
                lead.actor.pather.StartPath(Target, PathEndMode.Touch);
        };
        lead.defaultCompleteMode = ToilCompleteMode.Never;
        lead.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        lead.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return lead;
    }

    bool AnimalBesideStation()
    {
        if (Target == null || MilkBuilding == null || !Target.Spawned) return false;
        return MilkBuilding.OccupiedRect().ExpandedBy(1).Contains(Target.Position);
    }

    bool TrySendAnimalToStation()
    {
        if (Target?.jobs == null || MilkBuilding == null) return false;
        if (AnimalBesideStation()) return true;
        if (!TryFindStationStandCell(out IntVec3 cell)) return false;
        Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, cell);
        Target.jobs.StartJob(gotoJob, JobCondition.InterruptForced);
        return true;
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
