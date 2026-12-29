using System.Collections.Generic;
using MilkCum.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.SiblingBond;

public static class SiblingBondGizmos
{
    public static IEnumerable<Gizmo> GetGizmos(Pawn pawn)
    {
        if (pawn == null || !pawn.IsColonistPlayerControlled) yield break;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) yield break;
        GameComponent_SiblingBond.PairRecord rec;
        if (GameComponent_SiblingBond.Instance == null
            || !GameComponent_SiblingBond.Instance.TryGet(pawn, partner, out rec))
            yield break;

        if (!rec.twinContract)
        {
            bool can = SiblingBondRitualUtility.CanPerformTwinContract(pawn, out string failKey);
            var contract = new Command_Action
            {
                defaultLabel = "MilkCum.SiblingBond.Gizmo.Contract".Translate(),
                defaultDesc = "MilkCum.SiblingBond.Gizmo.ContractDesc".Translate(),
                icon = TexButton.Add,
                action = () => SiblingBondRitualUtility.TryPerformTwinContract(pawn),
            };
            if (!can)
                contract.Disable(failKey?.Translate());
            yield return contract;
        }
        else
        {
            yield return new Command_Toggle
            {
                defaultLabel = "MilkCum.SiblingBond.Gizmo.MutualLock".Translate(),
                defaultDesc = "MilkCum.SiblingBond.Gizmo.MutualLockDesc".Translate(),
                icon = TexButton.Delete,
                isActive = () => rec.twinMutualLock,
                toggleAction = () => SiblingBondRitualUtility.TrySetMutualLock(pawn, !rec.twinMutualLock),
            };
            yield return new Command_Toggle
            {
                defaultLabel = "MilkCum.SiblingBond.Gizmo.DeepEmpathy".Translate(),
                defaultDesc = "MilkCum.SiblingBond.Gizmo.EmpathyDesc".Translate(),
                icon = TexButton.Info,
                isActive = () => rec.deepEmpathy,
                toggleAction = () => SiblingBondRitualUtility.TrySetDeepEmpathy(pawn, !rec.deepEmpathy),
            };
        }
    }
}