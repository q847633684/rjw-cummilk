using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Bond;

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
            yield break;

        yield return new Command_Toggle
        {
            defaultLabel = "BodyFluid.SiblingBond.Gizmo.MutualLock".Translate(),
            defaultDesc = "BodyFluid.SiblingBond.Gizmo.MutualLockDesc".Translate(),
            icon = TexButton.Delete,
            isActive = () => rec.twinMutualLock,
            toggleAction = () => SiblingBondRitualUtility.TrySetMutualLock(pawn, !rec.twinMutualLock),
        };
    }
}