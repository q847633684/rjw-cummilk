using System.Collections.Generic;
using BodyFluid.Gear;
using BodyFluid.RJW;
using RimWorld;
using Verse;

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
}
