using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>提案 E：带锁吸奶泵关着且满度 ≥80% 时，自由殖民者每隔 0.5 日主动走向持钥人求开泵。</summary>
public class JobGiver_AskKeyholderUnlockPump : ThinkNode_JobGiver
{
    public const int CooldownTicks = 30000;
    static readonly Dictionary<int, int> LastAskTick = new();

    public static void ClearCooldowns() => LastAskTick.Clear();

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Dead || pawn.Downed || pawn.Drafted) return null;
        if (!pawn.IsColonist || pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony) return null;
        if (BodyFluidDefOf.BodyFluid_AskKeyholderUnlockPump == null) return null;

        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk == null || milk.maxFullness <= 0.01f || milk.Fullness / milk.maxFullness < 0.80f)
            return null;

        bool lockedPumpOff = false;
        Apparel bp = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        var bpc = bp?.TryGetComp<Comp_PortableBreastPump>();
        if (bpc != null && bpc.IsLockedPump && !bpc.AutoPump)
            lockedPumpOff = true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && nano.BreastsLocked && !nano.OpenBreasts && nano.BreastPumpMode == NanoPumpMode.Off)
            lockedPumpOff = true;
        if (!lockedPumpOff) return null;

        int now = Find.TickManager?.TicksGame ?? 0;
        if (LastAskTick.TryGetValue(pawn.thingIDNumber, out int last) && now - last < CooldownTicks)
            return null;

        Pawn keyholder = FindAvailableKeyholder(pawn);
        if (keyholder == null || !pawn.CanReach(keyholder, PathEndMode.Touch, Danger.Some))
            return null;

        LastAskTick[pawn.thingIDNumber] = now;
        return JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_AskKeyholderUnlockPump, keyholder);
    }

    static Pawn FindAvailableKeyholder(Pawn wearer)
    {
        var pawns = wearer.Map?.mapPawns?.FreeColonistsSpawned;
        if (pawns == null) return null;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn cand = pawns[i];
            if (cand == null || cand == wearer || cand.Dead || cand.Downed || cand.Drafted || !cand.Awake())
                continue;
            if (AccessGate.IsKeyholderForPart(cand, wearer, BodyFluid.Data.UnifiedBodyPort.Breasts))
                return cand;
        }
        return null;
    }
}
