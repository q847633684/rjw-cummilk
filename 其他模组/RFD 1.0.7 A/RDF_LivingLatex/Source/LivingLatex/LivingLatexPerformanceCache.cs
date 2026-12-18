#nullable disable
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace LivingLatex
{
    [StaticConstructorOnStartup]
    internal static class LivingLatexPerformanceBootstrap
    {
        static LivingLatexPerformanceBootstrap()
        {
            Log.Message("[Living Latex] TPS pass 2 shared pawn/apparel cache active.");
        }
    }

    // TPS pass 2 shared cache:
    // - builds the eligible humanlike pawn list once per 250-tick controller pass
    // - scans each pawn's worn apparel at most once for both Living Latex controllers
    internal sealed class LivingLatexWornSnapshot
    {
        internal Apparel standardCatsuit;
        internal Apparel transparentCatsuit;
        internal Apparel standardHarness;
        internal Apparel transparentHarness;
        internal Apparel standardMask;
        internal Apparel transparentMask;
    }

    internal static class LivingLatexPerformanceCache
    {
        private static int cachedTick = -1;
        private static readonly List<Pawn> eligiblePawns = new List<Pawn>();
        private static readonly Dictionary<int, LivingLatexWornSnapshot> wornByPawn =
            new Dictionary<int, LivingLatexWornSnapshot>();

        internal static IReadOnlyList<Pawn> EligiblePawns(int now)
        {
            EnsureTick(now);
            return eligiblePawns;
        }

        internal static LivingLatexWornSnapshot Worn(Pawn pawn, int now)
        {
            EnsureTick(now);

            if (pawn == null)
                return new LivingLatexWornSnapshot();

            LivingLatexWornSnapshot snapshot;
            if (wornByPawn.TryGetValue(pawn.thingIDNumber, out snapshot) && snapshot != null)
                return snapshot;

            snapshot = new LivingLatexWornSnapshot();
            List<Apparel> worn = pawn.apparel == null ? null : pawn.apparel.WornApparel;
            if (worn != null)
            {
                for (int i = 0; i < worn.Count; i++)
                {
                    Apparel apparel = worn[i];
                    ThingDef def = apparel == null ? null : apparel.def;
                    string name = def == null ? null : def.defName;
                    if (name == null) continue;

                    switch (name)
                    {
                        case "LL_LivingLatexCatsuit":
                            snapshot.standardCatsuit = apparel;
                            break;
                        case "LL_TransparentLivingLatexCatsuit":
                            snapshot.transparentCatsuit = apparel;
                            break;
                        case "LL_LivingLatexHarness":
                            snapshot.standardHarness = apparel;
                            break;
                        case "LL_TransparentLivingLatexHarness":
                            snapshot.transparentHarness = apparel;
                            break;
                        case "LL_LivingLatexKittenMask":
                            snapshot.standardMask = apparel;
                            break;
                        case "LL_TransparentLivingLatexKittenMask":
                            snapshot.transparentMask = apparel;
                            break;
                    }
                }
            }

            wornByPawn[pawn.thingIDNumber] = snapshot;
            return snapshot;
        }

        private static void EnsureTick(int now)
        {
            if (cachedTick == now) return;

            cachedTick = now;
            eligiblePawns.Clear();
            wornByPawn.Clear();

            IEnumerable<Pawn> all = PawnsFinder.All_AliveOrDead;
            if (all == null) return;

            foreach (Pawn pawn in all)
            {
                if (pawn == null || pawn.Dead || pawn.health == null || pawn.apparel == null ||
                    pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                    continue;

                eligiblePawns.Add(pawn);
            }
        }
    }
}
