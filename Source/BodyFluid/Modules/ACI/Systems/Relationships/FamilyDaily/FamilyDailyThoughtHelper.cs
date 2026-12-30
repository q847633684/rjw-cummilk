using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI;

public static class FamilyDailyThoughtHelper
{
    static ThoughtDef _miss;
    static ThoughtDef _reunion;
    static ThoughtDef _care;
    static ThoughtDef _worry;
    static ThoughtDef _squabble;

    static bool MoodOn => ACIMod.Settings != null && ACIMod.Settings.enableMoodThoughts;

    public static void TryGainMiss(Pawn pawn, Pawn kin)
    {
        if (!MoodOn || pawn?.needs?.mood?.thoughts?.memories == null) return;
        ThoughtDef def = MissDef();
        if (def != null) pawn.needs.mood.thoughts.memories.TryGainMemory(def, kin);
    }

    public static void TryGainReunion(Pawn pawn, Pawn kin)
    {
        if (!MoodOn || pawn?.needs?.mood?.thoughts?.memories == null) return;
        ThoughtDef def = ReunionDef();
        if (def != null) pawn.needs.mood.thoughts.memories.TryGainMemory(def, kin);
    }

    public static void TryGainCare(Pawn caregiver, Pawn patient)
    {
        if (!MoodOn) return;
        ThoughtDef def = CareDef();
        if (def == null) return;
        caregiver?.needs?.mood?.thoughts?.memories?.TryGainMemory(def, patient);
        patient?.needs?.mood?.thoughts?.memories?.TryGainMemory(def, caregiver);
    }

    public static void TryGainWorry(Pawn pawn, Pawn kin)
    {
        if (!MoodOn || pawn?.needs?.mood?.thoughts?.memories == null) return;
        ThoughtDef def = WorryDef();
        if (def == null) return;
        if (pawn.needs.mood.thoughts.memories.GetFirstMemoryOfDef(def) != null) return;
        pawn.needs.mood.thoughts.memories.TryGainMemory(def, kin);
    }

    public static void ClearWorry(Pawn pawn, Pawn kin)
    {
        ThoughtDef w = WorryDef();
        if (pawn?.needs?.mood?.thoughts?.memories == null || w == null) return;
        Thought_Memory m = pawn.needs.mood.thoughts.memories.GetFirstMemoryOfDef(w);
        if (m != null && m.otherPawn == kin) pawn.needs.mood.thoughts.memories.RemoveMemory(m);
    }

    public static void MaybeSquabble(Pawn a, Pawn b, FamilyDailyRecord rec)
    {
        if (!MoodOn || rec == null || rec.friction < 40f) return;
        if (!Rand.Chance(0.08f)) return;
        ThoughtDef s = SquabbleDef();
        if (s == null) return;
        a?.needs?.mood?.thoughts?.memories?.TryGainMemory(s, b);
        b?.needs?.mood?.thoughts?.memories?.TryGainMemory(s, a);
        rec.friction = Mathf.Max(0f, rec.friction - 8f);
    }

    public static string AtmosphereLine(Pawn viewer, Pawn other)
    {
        if (viewer == null || other == null) return null;
        var gc = GameComponent_FamilyDaily.Instance;
        if (gc == null || !gc.TryGet(viewer, other, out FamilyDailyRecord rec)) return null;
        if (rec.warmth >= 65f && rec.friction < 25f)
            return "BodyFluid.ACI.FamilyDaily.Atmosphere.Warm".Translate();
        if (rec.friction >= 45f)
            return "BodyFluid.ACI.FamilyDaily.Atmosphere.Friction".Translate();
        if (HasMemoryCode(rec, FamilyDailyMemoryCodes.CrisisTogether))
            return "BodyFluid.ACI.FamilyDaily.Atmosphere.SharedCrisis".Translate();
        if (rec.warmth >= 45f)
            return "BodyFluid.ACI.FamilyDaily.Atmosphere.Bonded".Translate();
        return null;
    }

    static ThoughtDef MissDef() => _miss ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("ACI_FamilyDaily_MissKin");
    static ThoughtDef ReunionDef() => _reunion ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("ACI_FamilyDaily_Reunion");
    static ThoughtDef CareDef() => _care ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("ACI_FamilyDaily_FamilyCare");
    static ThoughtDef WorryDef() => _worry ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("ACI_FamilyDaily_Worry");
    static ThoughtDef SquabbleDef() => _squabble ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("ACI_FamilyDaily_Squabble");

    static bool HasMemoryCode(FamilyDailyRecord rec, int code)
    {
        if (rec?.memories == null) return false;
        for (int i = 0; i < rec.memories.Count; i++)
            if (rec.memories[i]?.code == code) return true;
        return false;
    }
}