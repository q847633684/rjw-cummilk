using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>#25 互锁、#27 双生契约仪式与深度共鸣开关。</summary>
public static class SiblingBondRitualUtility
{
    const int ContractMinOpinion = 40;

    public static bool CanPerformTwinContract(Pawn pawn, out string failKey)
    {
        failKey = null;
        if (!SiblingBondState.PassesGlobalSwitch)
        {
            failKey = "MilkCum.SiblingBond.FailDisabled";
            return false;
        }
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner))
        {
            failKey = "MilkCum.SiblingBond.FailNoPartner";
            return false;
        }
        if (SiblingBondState.GetStatus(pawn, partner) is SiblingBondStatus.Separated or SiblingBondStatus.Memorial)
        {
            failKey = "MilkCum.SiblingBond.FailStatus";
            return false;
        }
        if (SiblingBondState.GetStage(pawn, partner) < SiblingBondStage.Bonded)
        {
            failKey = "MilkCum.SiblingBond.FailStageBonded";
            return false;
        }
        var gcCheck = GameComponent_SiblingBond.Instance;
        if (gcCheck == null || !gcCheck.TryGet(pawn, partner, out GameComponent_SiblingBond.PairRecord rec) || rec.twinContract)
        {
            failKey = "MilkCum.SiblingBond.FailAlreadyContract";
            return false;
        }
        if (pawn.relations.OpinionOf(partner) < ContractMinOpinion
            || partner.relations.OpinionOf(pawn) < ContractMinOpinion)
        {
            failKey = "MilkCum.SiblingBond.FailOpinion";
            return false;
        }
        if (!SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(pawn, partner))
        {
            failKey = "MilkCum.SiblingBond.FailPrivateRoom";
            return false;
        }
        return true;
    }

    public static bool TryPerformTwinContract(Pawn pawn)
    {
        if (!CanPerformTwinContract(pawn, out string failKey))
        {
            if (failKey != null)
                Messages.Message(failKey.Translate(), pawn, MessageTypeDefOf.RejectInput);
            return false;
        }
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return false;
        var gc = GameComponent_SiblingBond.Ensure();
        if (gc == null) return false;
        GameComponent_SiblingBond.PairRecord rec = gc.GetOrCreate(pawn, partner);
        rec.twinContract = true;
        rec.deepEmpathy = true;
        rec.pairStatus = SiblingBondStatus.Normal;
        TwinBondUtility.ApplyContractMarks(pawn, partner);
        SiblingBondState.NudgeEmotion(pawn, partner, 12f, 15f, -8f);
        SiblingBondState.NudgeEmotion(partner, pawn, 12f, 15f, -8f);
        gc.EnqueueEvent(ArchiveCodes.TwinContract, pawn, partner, 0);
        Messages.Message("MilkCum.SiblingBond.ContractDone".Translate(pawn.LabelShort, partner.LabelShort),
            new LookTargets(pawn, partner), MessageTypeDefOf.PositiveEvent);
        return true;
    }

    public static bool TrySetMutualLock(Pawn pawn, bool on)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return false;
        if (SiblingBondState.GetStage(pawn, partner) < SiblingBondStage.Bonded) return false;
        var gc = GameComponent_SiblingBond.Ensure();
        if (gc == null) return false;
        GameComponent_SiblingBond.PairRecord rec = gc.GetOrCreate(pawn, partner);
        if (on && !rec.twinContract && !SiblingBondUtility.MutualHolokeys(pawn, partner))
            return false;
        rec.twinMutualLock = on;
        if (on)
        {
            gc.RecordArchive(ArchiveCodes.MutualLock, pawn, partner);
            SiblingBondState.NudgeEmotion(pawn, partner, 6f, 8f, -3f);
            SiblingBondState.NudgeEmotion(partner, pawn, 6f, 8f, -3f);
        }
        return true;
    }

    public static bool TrySetDeepEmpathy(Pawn pawn, bool on)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return false;
        if (!SiblingBondState.DeepEmpathyEnabled(pawn, partner) && !recAllowsToggle(pawn, partner)) return false;
        var gc = GameComponent_SiblingBond.Ensure();
        if (gc == null) return false;
        gc.GetOrCreate(pawn, partner).deepEmpathy = on;
        TwinBondUtility.SyncEmpathyHediff(pawn, partner, on);
        return true;
    }

    static bool recAllowsToggle(Pawn a, Pawn b)
    {
        var gc = GameComponent_SiblingBond.Instance;
        return gc != null && gc.TryGet(a, b, out GameComponent_SiblingBond.PairRecord rec)
               && (rec.twinContract || SiblingBondState.GetStage(a, b) >= SiblingBondStage.Bonded);
    }
}