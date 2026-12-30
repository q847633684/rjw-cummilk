using System.Collections.Generic;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public static partial class LatexAssimilationSystem
{
    // Remote direct control for 100%-assimilated pawns when producer holds matching neural key.
    public static bool CanProducerRemoteControl(Pawn producer, Pawn target)
    {
        if (producer == null || target == null || producer == target) return false;
        if (producer.Dead || producer.Destroyed || target.Dead || target.Destroyed) return false;
        if (!producer.Spawned || !target.Spawned || producer.Map != target.Map) return false;
        if (!producer.IsColonistPlayerControlled && producer.Faction != Faction.OfPlayer) return false;

        HediffComp_LatexAssimilation ctrl = GetController(target);
        if (ctrl == null || !ctrl.cachedIsFullyAssimilated || ctrl.producer != producer) return false;

        HediffComp_NeuralKeyring keyring = NeuralKeyringUtility.GetKeyring(producer);
        if (keyring == null) return false;

        List<Apparel> worn = target.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            string key = Comp_LockableApparel.GetKey(worn[i]);
            if (!string.IsNullOrEmpty(key) && keyring.HasKey(key))
                return true;
        }
        return false;
    }

    public static IEnumerable<Gizmo> BuildProducerKeyringRemoteGizmos(Pawn producer)
    {
        if (producer == null || producer.Dead || !producer.Spawned || producer.Map?.mapPawns == null)
            yield break;
        if (!producer.IsColonistPlayerControlled)
            yield break;

        // Remote emergency deploy for 100%-assimilated pawns housed inside Display Pods.
        foreach (Building_LatexDisplayPod pod in Building_LatexDisplayPod.AllPodsOnMap(producer.Map))
        {
            Pawn occ = pod.Occupant;
            if (occ == null || occ == producer || occ.Dead) continue;
            if (!IsPawnFullyAssimilated(occ)) continue;
            if (GetPawnAssimilationProducer(occ) != producer) continue;

            Building_LatexDisplayPod capturedPod = pod;
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.LatexDisplayPod.RemoteDeployLabel".Translate(occ.LabelShort),
                defaultDesc = "BodyFluid.LatexDisplayPod.RemoteDeployDesc".Translate(occ.LabelShort),
                icon = RemoteDeployIcon,
                action = () => capturedPod.EjectContents(),
            };
        }
    }

    static Texture2D _cachedRemoteDeployIcon;
    static Texture2D RemoteDeployIcon => _cachedRemoteDeployIcon ??= ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? BaseContent.BadTex;
}
