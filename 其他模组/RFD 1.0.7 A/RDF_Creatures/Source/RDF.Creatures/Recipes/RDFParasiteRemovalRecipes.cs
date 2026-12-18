using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class Recipe_RemoveRDFFacehuggerEggs : Recipe_RemoveHediff
    {
        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            HediffDef target = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerEggs");
            bool hadTarget = pawn?.health?.hediffSet != null && target != null && pawn.health.hediffSet.HasHediff(target);

            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (hadTarget && pawn?.health?.hediffSet != null && target != null && !pawn.health.hediffSet.HasHediff(target))
                RDFCreatureThoughtUtility.TryGainMemory(pawn, "RDF_FacehuggerEggsRemoved", billDoer);
        }
    }

    public class Recipe_RemoveRDFLatexWigglerColony : Recipe_RemoveHediff
    {
        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            HediffDef target = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_LatexWigglerColony");
            bool hadTarget = pawn?.health?.hediffSet != null && target != null && pawn.health.hediffSet.HasHediff(target);

            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (hadTarget && pawn?.health?.hediffSet != null && target != null && !pawn.health.hediffSet.HasHediff(target))
                RDFCreatureThoughtUtility.TryGainMemory(pawn, "RDF_LatexWigglerColonyRemoved", billDoer);
        }
    }
}
