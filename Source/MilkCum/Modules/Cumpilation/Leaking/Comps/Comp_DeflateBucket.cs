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
using MilkCum.Milk.Helpers;

namespace Cumpilation.Leaking;

public class CompProperties_DeflateBucket : CompProperties
{
    public float deflateMult = 1f;
    public float deflateRate = 1f;
    public CompProperties_DeflateBucket()
    {
        compClass = typeof(Comp_DeflateBucket);
    }
}

public class Comp_DeflateBucket : ThingComp
{
    private CompProperties_DeflateBucket Props => (CompProperties_DeflateBucket)props;
    public float deflateMult => Props.deflateMult;
    public float deflateRate => Props.deflateRate;

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        if (!selPawn.health.hediffSet.HasHediff(DefOfs.Cumpilation_Cumflation))
        {
            yield return new FloatMenuOption("MilkCum.DeflateIntoNotInflated".Translate(parent.Label), null);
            yield break;
        }
        if (!MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(selPawn, selPawn, MilkCum.Milk.Data.UnifiedBodyPort.Vagina, out string fail))
        {
            yield return new FloatMenuOption(
                "MilkCum.DeflateInto".Translate(parent.Label) + ": " + fail.Translate(), null);
            yield break;
        }
        yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption("MilkCum.DeflateInto".Translate(parent.Label), delegate
        {
            Job job = JobMaker.MakeJob(DefOfs.DeflateBucket, parent);
            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }), selPawn, parent);
    }
}
