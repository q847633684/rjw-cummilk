using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Compat;

/// <summary>ACI 零耦合轻读：Strong Blood / Inbred / 血亲亲喂 / Kin Seeking。不改 ACI 继承核心。</summary>
public static class AciLactationCompat
{
    static readonly string[] StrongBloodGenes =
    {
        "ACI_Strong_Blood", "ACI_Strong_Blood_Gen2", "ACI_Strong_Blood_Gen3",
    };
    static readonly string[] InbredGenes =
    {
        "ACI_Inbred", "ACI_Inbred_Gen2", "ACI_Inbred_Gen3", "Inbred",
    };

    static GeneDef[] _strongBlood;
    static GeneDef[] _inbred;
    static ThoughtDef _strongBloodNurse;
    static bool _resolved;

    static void Resolve()
    {
        if (_resolved) return;
        _resolved = true;
        _strongBlood = ResolveGenes(StrongBloodGenes);
        _inbred = ResolveGenes(InbredGenes);
        _strongBloodNurse = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_AciStrongBloodNursed")
            ?? BodyFluidDefOf.BodyFluid_NursedBy;
    }

    static GeneDef[] ResolveGenes(string[] names)
    {
        var list = new System.Collections.Generic.List<GeneDef>(names.Length);
        for (int i = 0; i < names.Length; i++)
        {
            GeneDef g = DefDatabase<GeneDef>.GetNamedSilentFail(names[i]);
            if (g != null) list.Add(g);
        }
        return list.ToArray();
    }

    static bool HasAny(Pawn p, GeneDef[] genes)
    {
        if (p?.genes == null || genes == null) return false;
        for (int i = 0; i < genes.Length; i++)
        {
            if (genes[i] != null && p.genes.HasActiveGene(genes[i]))
                return true;
        }
        return false;
    }

    public static bool HasStrongBlood(Pawn p)
    {
        Resolve();
        return HasAny(p, _strongBlood);
    }

    public static bool HasInbred(Pawn p)
    {
        Resolve();
        return HasAny(p, _inbred);
    }

    /// <summary>同乘区占用：有 ACI 血脉基因时 Biotech/本模泌乳基因簇不再叠乘。</summary>
    public static bool OccupiesLactationGeneSlot(Pawn p)
        => HasStrongBlood(p) || HasInbred(p);

    /// <summary>流速轻修正：强血 +8%，近亲 -8%。</summary>
    public static float GetFlowMultiplier(Pawn p)
    {
        float m = 1f;
        if (HasStrongBlood(p)) m *= 1.08f;
        if (HasInbred(p)) m *= 0.92f;
        return Mathf.Clamp(m, 0.85f, 1.15f);
    }

    /// <summary>乳腺炎 MTB 乘数：强血拉长，近亲缩短。</summary>
    public static float GetMastitisMtbMultiplier(Pawn p)
    {
        float m = 1f;
        if (HasStrongBlood(p)) m *= 1.15f;
        if (HasInbred(p)) m *= 0.9f;
        return Mathf.Clamp(m, 0.8f, 1.25f);
    }

    /// <summary>精液产出轻修正；无 ACI 时 1。</summary>
    public static float GetSemenOutputMultiplier(Pawn p)
    {
        float m = 1f;
        if (HasStrongBlood(p)) m *= 1.1f;
        if (HasInbred(p)) m *= 0.95f;
        return Mathf.Clamp(m, 0.85f, 1.2f);
    }

    /// <summary>强血母亲亲喂亲子：正面记忆；非血脉奶妈仍走 WetNurseBond。</summary>
    public static void NotifyBloodKinBreastfeed(Pawn mother, Pawn baby)
    {
        Resolve();
        if (mother == null || baby == null) return;
        if (!HasStrongBlood(mother)) return;
        if (baby.GetMother() != mother && baby.GetFather() != mother) return;
        if (_strongBloodNurse != null)
            baby.needs?.mood?.thoughts?.memories?.TryGainMemory(_strongBloodNurse, mother);
    }

    /// <summary>理念 ACI_Kin_Seeking_Favored：血亲受孕/授精时轻度正面想法。</summary>
    public static bool HasKinSeekingFavored(Pawn p)
    {
        if (p?.Ideo?.PreceptsListForReading == null) return false;
        var precepts = p.Ideo.PreceptsListForReading;
        for (int i = 0; i < precepts.Count; i++)
        {
            if (precepts[i]?.def?.defName == "ACI_Kin_Seeking_Favored")
                return true;
        }
        return false;
    }

    public static void NotifyKinSeekingConception(Pawn mother, Pawn father)
    {
        if (mother == null || father == null) return;
        if (!HasKinSeekingFavored(mother) && !HasKinSeekingFavored(father)) return;
        if (!AreBloodKin(mother, father)) return;
        ThoughtDef t = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_AciKinSeekingConception");
        if (t == null) return;
        if (HasKinSeekingFavored(mother))
            mother.needs?.mood?.thoughts?.memories?.TryGainMemory(t, father);
        if (HasKinSeekingFavored(father))
            father.needs?.mood?.thoughts?.memories?.TryGainMemory(t, mother);
    }

    static bool HasMeme(Pawn p, string memeDefName)
    {
        if (p?.Ideo?.memes == null) return false;
        var memes = p.Ideo.memes;
        for (int i = 0; i < memes.Count; i++)
        {
            if (memes[i]?.defName == memeDefName)
                return true;
        }
        return false;
    }

    static bool HasPreceptName(Pawn p, string preceptDefName)
    {
        if (p?.Ideo?.PreceptsListForReading == null) return false;
        var precepts = p.Ideo.PreceptsListForReading;
        for (int i = 0; i < precepts.Count; i++)
        {
            if (precepts[i]?.def?.defName == preceptDefName)
                return true;
        }
        return false;
    }

    static bool HasTraitName(Pawn p, string traitDefName)
    {
        TraitDef t = DefDatabase<TraitDef>.GetNamedSilentFail(traitDefName);
        return t != null && p?.story?.traits?.HasTrait(t) == true;
    }

    public static bool HasBloodlinePurityMeme(Pawn p)
        => HasMeme(p, "ACI_IncestuousMeme") || HasPreceptName(p, "Incestuos_IncestOnly");

    public static bool HasIncestuousIdeologyOrTrait(Pawn p)
    {
        if (p == null) return false;
        return HasMeme(p, "ACI_IncestuousMeme")
            || HasTraitName(p, "ACI_Incestuous")
            || HasPreceptName(p, "Incestuos_Free")
            || HasPreceptName(p, "Incestuos_IncestOnly")
            || HasPreceptName(p, "ACI_Kin_Seeking_Favored");
    }

    /// <summary>ACI 血缘立场是否认可两人的血亲亲密/体液共享。</summary>
    public static bool IsKinshipApprovedByAci(Pawn a, Pawn b)
    {
        if (a == null || b == null || !AreBloodKin(a, b)) return false;
        if (!HasIncestuousIdeologyOrTrait(a) && !HasIncestuousIdeologyOrTrait(b)) return false;
        try
        {
            return BodyFluid.ACI.Systems.Relationships.KinshipPreferenceValidator.IsRelationshipAllowedByKinshipPreference(a, b);
        }
        catch
        {
            return true;
        }
    }

    /// <summary>点子 A：血缘至上文化下冻精/授精/灌注的纯度反馈。</summary>
    public static void NotifyBloodlineInsemination(Pawn recipient, Pawn donor)
    {
        if (recipient == null || donor == null) return;
        bool purityMeme = HasBloodlinePurityMeme(recipient) || HasKinSeekingFavored(recipient);
        if (!purityMeme) return;
        bool isKin = AreBloodKin(recipient, donor);
        if (isKin)
        {
            ThoughtDef t = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_AciBloodlineConception");
            if (t != null)
                recipient.needs?.mood?.thoughts?.memories?.TryGainMemory(t, donor);
            NotifyKinSeekingConception(recipient, donor);
        }
        else if (HasBloodlinePurityMeme(recipient))
        {
            ThoughtDef d = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_AciBloodlineDiluted");
            if (d != null)
                recipient.needs?.mood?.thoughts?.memories?.TryGainMemory(d);
        }
    }

    public static bool AreBloodKin(Pawn a, Pawn b)
    {
        if (a == null || b == null || a == b) return false;
        if (a.GetMother() == b || a.GetFather() == b
            || b.GetMother() == a || b.GetFather() == a)
            return true;
        if (a.relations == null) return false;
        try
        {
            foreach (Pawn p in a.relations.FamilyByBlood)
            {
                if (p == b) return true;
            }
        }
        catch
        {
            // API 变动时退回父母判定
        }
        return false;
    }
}
