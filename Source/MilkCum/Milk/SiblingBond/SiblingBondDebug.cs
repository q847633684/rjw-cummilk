using System.Collections.Generic;
using LudeonTK;
using MilkCum.Milk.Helpers;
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
        sb.AppendLine($"Adult: {p.IsAdult()}  Feature: {SiblingBondUtility.FeatureEnabled}");
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(p, out Pawn partner))
        {
            sb.AppendLine("Sibling partner: none");
            return sb.ToString();
        }
        sb.AppendLine($"Partner: {partner.LabelShort}");
        sb.AppendLine($"Stage: {SiblingBondUtility.GetBondStage(p, partner)}");
        var rec = GameComponent_SiblingBond.Instance?.GetOrCreate(p, partner);
        if (rec != null)
            sb.AppendLine($"BondStrength: {rec.bondStrength}  Contract: {rec.twinContract}  Empathy: {rec.deepEmpathy}");
        sb.AppendLine($"Private bedroom: {SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(p, partner)}");
        sb.AppendLine($"Exclusivity sample ingest: {SiblingExclusivityHelper.IsOutsiderBlocked(p, partner, SiblingExclusivityHelper.BlockContext.IngestFluid)}");
        return sb.ToString();
    }
}