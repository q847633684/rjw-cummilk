using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Cumpilation.Reactions;

/// <summary>
/// Thought class that uses record to select active stage 
/// Initially taken from Ameravashis Sexperience, extended to cover multiple fluids, optional quirks and traits that hardwire results.
/// </summary>
public class Thought_Recordbased : Thought_Memory
{
    private ThoughtDefExtension_StageFromConsumption extension;
    protected ThoughtDefExtension_StageFromConsumption Extension => extension ?? (extension = def.GetModExtension<ThoughtDefExtension_StageFromConsumption>());

    /// <summary>
    /// This method is called for every thought right after the pawn is assigned
    /// </summary>
    public override bool TryMergeWithExistingMemory(out bool showBubble)
    {
        if (pawn == null)
        {
            showBubble = false;
            return false;
        }

        UpdateCurStage();
        return base.TryMergeWithExistingMemory(out showBubble);
    }

    public void UpdateCurStage()
    {
        if (pawn == null) return;
        ModLog.Debug($"Trying to add / update thought {this.def.defName} for {pawn}");
        ThoughtDefExtension_StageFromConsumption ext = Extension;
        if (ext == null)
        {
            ModLog.Debug($"Did not have a Extension for {this.GetType().FullName} ");
            return;
        }
        SetForcedStage(ext.GetStageIndex(pawn));
    }

    public override void Init()
    {
        base.Init();
        UpdateCurStage();
    }

}
