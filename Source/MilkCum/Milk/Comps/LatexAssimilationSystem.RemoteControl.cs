using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Buildings;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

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

    public static IEnumerable<Gizmo> BuildRemoteControlGizmos(Pawn producer, Pawn target, bool includeTargetPrefix)
    {
        string prefix = includeTargetPrefix ? target.LabelShort + ": " : "";

        // 1. Remote portable pump toggle (if any portable pump worn)
        List<Apparel> worn = target.apparel?.WornApparel;
        bool hasAnyPump = false;
        bool anyPumpOn = false;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                Comp_PortableBreastPump bp = ap.TryGetComp<Comp_PortableBreastPump>();
                Comp_PortableCumPump cp = ap.TryGetComp<Comp_PortableCumPump>();
                Comp_PortableVaginaPump vp = ap.TryGetComp<Comp_PortableVaginaPump>();
                if (bp != null) { hasAnyPump = true; if (bp.AutoPump) anyPumpOn = true; }
                if (cp != null) { hasAnyPump = true; if (cp.AutoPump) anyPumpOn = true; }
                if (vp != null) { hasAnyPump = true; if (vp.AutoPump) anyPumpOn = true; }
            }
        }

        if (hasAnyPump)
        {
            yield return new Command_Toggle
            {
                defaultLabel = prefix + "MilkCum.LatexAssim.RemotePump".Translate(),
                defaultDesc = "MilkCum.LatexAssim.RemotePumpDesc".Translate(target.LabelShort),
                icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableBreastPump", reportFailure: false) ?? BaseContent.BadTex,
                isActive = () => anyPumpOn,
                toggleAction = () => ToggleAllPortablePumps(target, !anyPumpOn),
            };
        }

        // 2. Remote MilkCum_NanoBodysuit form selector
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano != null)
        {
            yield return new Command_Action
            {
                defaultLabel = prefix + "MilkCum.LatexAssim.RemoteNanoForm".Translate(),
                defaultDesc = "MilkCum.LatexAssim.RemoteNanoFormDesc".Translate(target.LabelShort),
                icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
                action = () => OpenRemoteNanoMenu(target, nano),
            };
        }

        // 3. Remote standby / hibernation toggle
        HediffDef standbyDef = MilkCumDefOf.MilkCum_RemoteLatexStandby;
        if (standbyDef != null)
        {
            bool isStandby = target.health?.hediffSet?.HasHediff(standbyDef) == true;
            yield return new Command_Toggle
            {
                defaultLabel = prefix + "MilkCum.LatexAssim.RemoteStandby".Translate(),
                defaultDesc = "MilkCum.LatexAssim.RemoteStandbyDesc".Translate(target.LabelShort),
                icon = TexCommand.DesirePower,
                isActive = () => target.health?.hediffSet?.HasHediff(standbyDef) == true,
                toggleAction = () =>
                {
                    SyncMarkerHediff(target, standbyDef, !isStandby);
                    target.Drawer?.renderer?.SetAllGraphicsDirty();
                }
            };
        }
    }

    static void ToggleAllPortablePumps(Pawn target, bool on)
    {
        List<Apparel> worn = target?.apparel?.WornApparel;
        if (worn == null) return;
        for (int i = 0; i < worn.Count; i++)
        {
            worn[i].TryGetComp<Comp_PortableBreastPump>()?.SetAutoPump(on);
            worn[i].TryGetComp<Comp_PortableCumPump>()?.SetAutoPump(on);
            worn[i].TryGetComp<Comp_PortableVaginaPump>()?.SetAutoPump(on);
        }
    }

    static void OpenRemoteNanoMenu(Pawn target, Comp_NanoBodysuit nano)
    {
        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.None)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.None)),
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Suit)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.Suit)),
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Robe)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.Robe)),
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Harness)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.Harness)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.None)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.None)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Hood)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.Hood)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Cat)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.Cat)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Glory)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.Glory)),
            new FloatMenuOption("MilkCum.NanoRemoteToggleTransparent".Translate(
                    nano.TransparentMode ? "MilkCum.NanoAppearanceOpaque".Translate() : "MilkCum.NanoAppearanceTransparent".Translate()),
                () => nano.SetTransparentMode(!nano.TransparentMode, byKeyholder: true)),
        };
        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static IEnumerable<Gizmo> BuildProducerKeyringRemoteGizmos(Pawn producer)
    {
        if (producer == null || producer.Dead || !producer.Spawned || producer.Map?.mapPawns == null)
            yield break;
        if (HediffComp_NeuralKeyring_SelectedCheck(producer) == false)
            yield break;

        var pawns = producer.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn candidate = pawns[i];
            if (candidate == null || candidate == producer || candidate.Dead) continue;
            // Avoid duplicating gizmos when both producer and assimilated pawn are selected.
            if (Find.Selector?.SelectedPawns != null && Find.Selector.SelectedPawns.Contains(candidate))
                continue;
            if (!CanProducerRemoteControl(producer, candidate)) continue;

            foreach (Gizmo g in BuildRemoteControlGizmos(producer, candidate, includeTargetPrefix: true))
                yield return g;
        }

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
                defaultLabel = "MilkCum.LatexDisplayPod.RemoteDeployLabel".Translate(occ.LabelShort),
                defaultDesc = "MilkCum.LatexDisplayPod.RemoteDeployDesc".Translate(occ.LabelShort),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? BaseContent.BadTex,
                action = () => capturedPod.EjectContents(),
            };
        }
    }

    static bool HediffComp_NeuralKeyring_SelectedCheck(Pawn producer)
        => producer.IsColonistPlayerControlled;
}
