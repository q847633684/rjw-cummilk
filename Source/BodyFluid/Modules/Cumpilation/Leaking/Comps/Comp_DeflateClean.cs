using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld;
using Verse.Noise;
using RimWorld.QuestGen;
using rjw;
using Cumpilation.Cumflation;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

public class CompProperties_DeflateClean : CompProperties
{
    public float deflateRate = 1f;
    public CompProperties_DeflateClean()
    {
        compClass = typeof(Comp_DeflateClean);
    }
}

public class Comp_DeflateClean : ThingComp
{
    private CompProperties_DeflateClean Props => (CompProperties_DeflateClean)props;
    public float deflateRate => Props.deflateRate;

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        if (!selPawn.health.hediffSet.HasHediff(DefOfs.Cumpilation_Cumflation))
        {
            yield return new FloatMenuOption("BodyFluid.DeflateIntoNotInflated".Translate(parent.Label), null);
            yield break;
        }
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(selPawn, selPawn, BodyFluid.Data.UnifiedBodyPort.Vagina, out string fail))
        {
            yield return new FloatMenuOption(
                "BodyFluid.DeflateInto".Translate(parent.Label) + ": " + fail.Translate(), null);
            yield break;
        }
        yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption("BodyFluid.DeflateInto".Translate(parent.Label), delegate
        {
            Job job = JobMaker.MakeJob(DefOfs.DeflateClean, parent);
            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }), selPawn, parent);
    }
}
