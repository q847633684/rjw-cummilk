using System.Collections.Generic;
using BodyFluid.ACI.Core.Utilities;
using RimWorld.Planet;
using Verse;

namespace BodyFluid.ACI.Systems.Genetics;

public class BloodlineGeneWorldData : WorldComponent
{
    private HashSet<int> _pawnsWithBloodlineGenes = new HashSet<int>();

    public BloodlineGeneWorldData(World world)
        : base(world)
    {
    }

    public void RegisterPawn(Pawn pawn)
    {
        if (pawn != null)
        {
            _pawnsWithBloodlineGenes.Add(pawn.thingIDNumber);
        }
    }

    public void DeregisterPawn(Pawn pawn)
    {
        if (pawn != null)
        {
            _pawnsWithBloodlineGenes.Remove(pawn.thingIDNumber);
        }
    }

    public IEnumerable<Pawn> GetPawnsWithBloodlineGenes()
    {
        List<int> list = new List<int>();
        List<Pawn> list2 = new List<Pawn>();
        foreach (int pawnsWithBloodlineGene in _pawnsWithBloodlineGenes)
        {
            Pawn pawnById = PawnHelper.GetPawnById(pawnsWithBloodlineGene);
            if (pawnById != null && !pawnById.Dead)
            {
                list2.Add(pawnById);
            }
            else
            {
                list.Add(pawnsWithBloodlineGene);
            }
        }
        foreach (int item in list)
        {
            _pawnsWithBloodlineGenes.Remove(item);
        }
        return list2;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref _pawnsWithBloodlineGenes, "pawnsWithBloodlineGenes", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars && _pawnsWithBloodlineGenes == null)
        {
            _pawnsWithBloodlineGenes = new HashSet<int>();
        }
    }
}
