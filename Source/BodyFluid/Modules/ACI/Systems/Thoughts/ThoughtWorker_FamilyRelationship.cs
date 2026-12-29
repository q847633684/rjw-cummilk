using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Ideology;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Thoughts;

public class ThoughtWorker_FamilyRelationship : ThoughtWorker
{
    private PreceptHandler? preceptHandler;

    private PreceptHandler PreceptHandler
    {
        get
        {
            PreceptHandler obj = this.preceptHandler;
            if (obj == null)
            {
                PreceptHandler obj2 = ACIMod.PreceptHandler ?? new PreceptHandler();
                PreceptHandler preceptHandler = obj2;
                this.preceptHandler = obj2;
                obj = preceptHandler;
            }
            return obj;
        }
    }

    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn otherPawn)
    {
        if (!PawnHelper.AreBothAlive(p, otherPawn) || !FamilyUtility.AreRelatedByBlood(p, otherPawn))
        {
            return false;
        }
        PreceptHandler preceptHandler = PreceptHandler;
        if (!preceptHandler.PawnHasPrecept(p, "ACI_Kin_Seeking_Favored") || !preceptHandler.PawnHasPrecept(otherPawn, "ACI_Kin_Seeking_Favored"))
        {
            return false;
        }
        Pawn spouseOrLover = FamilyUtility.GetSpouseOrLover(otherPawn);
        return spouseOrLover != null && PawnHelper.IsValidForRelationships(spouseOrLover) && FamilyUtility.AreRelatedByBlood(p, spouseOrLover);
    }
}
