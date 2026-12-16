using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Cumpilation.Bukkake.Visuals;

public static class BukkakeTierCache
{
    struct Key : IEquatable<Key>
    {
        public readonly int PawnId;
        public readonly ushort ControllerHash;

        public Key(int pawnId, ushort controllerHash)
        {
            PawnId = pawnId;
            ControllerHash = controllerHash;
        }

        public bool Equals(Key other) => PawnId == other.PawnId && ControllerHash == other.ControllerHash;
        public override int GetHashCode() => (PawnId * 397) ^ ControllerHash;
    }

    struct Tiers
    {
        public byte Head;
        public byte Body;
    }

    static readonly Dictionary<Key, Tiers> Cache = new(64);
    static readonly HashSet<string> HeadPartNames = new(StringComparer.Ordinal)
    {
        "Head", "Jaw", "Neck", "Ear", "Eye", "Nose"
    };

    public static byte GetTier(Pawn pawn, Hediff controller, bool isHead)
    {
        if (pawn == null || controller?.def == null) return 0;
        var key = new Key(pawn.thingIDNumber, controller.def.shortHash);
        if (!Cache.TryGetValue(key, out Tiers tiers))
        {
            tiers = ComputeTiers(pawn, controller);
            Cache[key] = tiers;
        }
        return isHead ? tiers.Head : tiers.Body;
    }

    public static void Refresh(Pawn pawn, Hediff_CoverageController controller)
    {
        if (pawn == null || controller?.def == null) return;
        Cache[new Key(pawn.thingIDNumber, controller.def.shortHash)] = ComputeTiers(pawn, controller);
    }

    public static void Remove(Pawn pawn, HediffDef controllerDef)
    {
        if (pawn == null || controllerDef == null) return;
        Cache.Remove(new Key(pawn.thingIDNumber, controllerDef.shortHash));
    }

    public static void Clear() => Cache.Clear();

    static Tiers ComputeTiers(Pawn pawn, Hediff controller)
    {
        float headSum = 0f;
        float bodySum = 0f;
        List<Hediff> hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs != null)
        {
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null || h == controller) continue;
                var ctrlProp = h.def?.CompProps<HediffCompProperties_SpawnOrAdjustControllerHediff>();
                if (ctrlProp == null || ctrlProp.controller != controller.def) continue;

                string partName = h.Part?.def?.defName;
                if (partName != null && HeadPartNames.Contains(partName))
                    headSum += h.Severity;
                else
                    bodySum += h.Severity;
            }
        }

        byte headTier = 0;
        if (headSum >= 0.85f) headTier = 3;
        else if (headSum >= 0.45f) headTier = 2;
        else if (headSum >= 0.14f) headTier = 1;

        byte bodyTier = 0;
        if (controller.Severity >= 0.80f || bodySum >= 2.2f) bodyTier = 3;
        else if (controller.Severity >= 0.55f || bodySum >= 1.1f) bodyTier = 2;
        else if (controller.Severity >= 0.25f || bodySum >= 0.35f) bodyTier = 1;

        return new Tiers { Head = headTier, Body = bodyTier };
    }
}