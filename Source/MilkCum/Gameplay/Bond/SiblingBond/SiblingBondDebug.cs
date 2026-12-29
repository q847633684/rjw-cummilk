using System.Collections.Generic;
using LudeonTK;
using MilkCum.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

public static class SiblingBondDebug
{
    [DebugAction("MilkCum", "Sibling bond diag", allowedGameStates = AllowedGameStates.PlayingOnMap, actionType = DebugActionType.ToolMapForPawns)]
    static void Dump(List<Pawn> pawns)
    {
        if (pawns == null || pawns.Count == 0) return;
        Pawn p = pawns[0];
        Log.Message(BuildReport(p));
    }

    public static string BuildReport(Pawn p)
    {
        if (p == null) return "null pawn";
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"AdultHumanlike: {SiblingBondUtility.IsAdultHumanlike(p)}  Feature: {SiblingBondUtility.FeatureEnabled}");
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(p, out Pawn partner))
        {
            sb.AppendLine("Sibling partner: none");
            return sb.ToString();
        }
        sb.AppendLine($"Partner: {partner.LabelShort}");
        sb.AppendLine($"Romance gate: {PawnHelper.IsValidForRomance(p)} / {PawnHelper.IsValidForRomance(partner)}");
        sb.AppendLine($"Stage: {SiblingBondState.GetStage(p, partner)}  Status: {SiblingBondState.GetStatus(p, partner)}");
        GameComponent_SiblingBond.PairRecord rec = null;
        GameComponent_SiblingBond.Instance?.TryGet(p, partner, out rec);
        if (rec != null)
        {
            var em = SiblingBondState.GetEmotion(p, partner);
            sb.AppendLine($"Contract: {rec.twinContract}  MutualLock: {rec.twinMutualLock}  Empathy: {rec.deepEmpathy}");
            sb.AppendLine($"Trust/Attach/Resent → {em.trust:0.#}/{em.attachment:0.#}/{em.resentment:0.#}");
        }
        sb.AppendLine($"Private bedroom: {SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(p, partner)}");
        sb.AppendLine($"Exclusivity sample ingest: {SiblingExclusivityHelper.IsOutsiderBlocked(p, partner, SiblingExclusivityHelper.BlockContext.IngestFluid)}");
        return sb.ToString();
    }
}