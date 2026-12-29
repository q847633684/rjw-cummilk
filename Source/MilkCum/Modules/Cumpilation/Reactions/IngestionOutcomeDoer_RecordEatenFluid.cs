using RimWorld;
using rjw;
using Verse;

namespace Cumpilation.Reactions;

/// <summary>
/// Handles the updating (and thought-giving) when pawns consume meals with fluid based ingredients.
///
/// To work, there need to be two defs:
/// - A RecordFluidMappingDef
/// - The IngestionOutComeDoer
/// </summary>
public class IngestionOutcomeDoer_RecordEatenFluid : IngestionOutcomeDoer
{
    public SexFluidDef fluid;
    public float unitAmount = 1.0f;

    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn?.records == null || pawn.IsAnimal()) return;
        if (ingested == null || ingestedCount <= 0) return;

        float amount = ingestedCount * unitAmount;
        if (amount <= 0f) return;
        ModLog.Debug($"{pawn} ingested {ingestedCount}x {ingested}, updating records for {fluid} by {amount} ml");
        var mapping = ReactionUtility.LookupFluid(fluid);

        if (mapping == null)
        {
            ModLog.Warning($"Tried to lookup the Mapping for {fluid} in `IngestionOutcomeDoer_RecordEatenFluid`, but failed");
            return;
        }
        pawn.records.Increment(mapping.numConsumedRecord);
        pawn.records.AddTo(mapping.amountConsumedRecord, amount);

        if (Settings.EnableProgressingConsumptionThoughts)
        {
            ReactionUtility.TryGiveThought(mapping, pawn);
        }
    }
}
