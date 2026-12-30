using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 中式精细家庭称谓：只改 UI 文案，不新增/替换原版 PawnRelationDef。
/// 见 记忆库/要点.md。
/// </summary>
public static class ChineseKinshipHelper
{
    static readonly HashSet<string> ChineseLanguageFolders = new(System.StringComparer.OrdinalIgnoreCase)
    {
        "ChineseSimplified",
        "ChineseTraditional",
    };

    static PawnRelationDef _parentInLaw;
    static PawnRelationDef _childInLaw;
    static PawnRelationDef _siblingInLaw;
    static PawnRelationDef _stepparent;
    static PawnRelationDef _stepchild;
    static PawnRelationDef _grandnephewOrGrandniece;
    static PawnRelationDef _cousinOnceRemoved;
    static PawnRelationDef _secondCousin;
    static PawnRelationDef _bonded;
    static bool _extraDefsResolved;

    /// <summary>当前语言为简繁中文，或设置强制开启时生效。</summary>
    public static bool ShouldApply
    {
        get
        {
            if (BodyFluidSettings.forceChineseKinshipLabels)
                return true;
            string folder = LanguageDatabase.activeLanguage?.folderName;
            return !string.IsNullOrEmpty(folder) && ChineseLanguageFolders.Contains(folder);
        }
    }

    /// <summary>
    /// 尝试把原版关系 def 解析为精细中文称谓。无法判定时返回 false（调用方回退原版 label）。
    /// </summary>
    public static bool TryGetChineseRelationLabel(Pawn self, Pawn other, PawnRelationDef def, out string label)
    {
        label = null;
        if (self == null || other == null || def == null || self == other)
            return false;

        try
        {
            EnsureExtraDefs();

            if (def == PawnRelationDefOf.Parent)
                return TryParent(other, out label);
            if (def == PawnRelationDefOf.Child)
                return TryChild(other, out label);
            if (def == PawnRelationDefOf.Sibling)
                return TrySibling(self, other, isHalf: false, out label);
            if (def == PawnRelationDefOf.HalfSibling)
                return TrySibling(self, other, isHalf: true, out label);
            if (def == PawnRelationDefOf.Grandparent)
                return TryGrandparent(self, other, out label);
            if (def == PawnRelationDefOf.Grandchild)
                return TryGrandchild(self, other, out label);
            if (def == PawnRelationDefOf.UncleOrAunt)
                return TryUncleOrAunt(self, other, out label);
            if (def == PawnRelationDefOf.NephewOrNiece)
                return TryNephewOrNiece(self, other, out label);
            if (def == PawnRelationDefOf.Cousin)
                return TryCousin(self, other, out label);
            if (def == PawnRelationDefOf.GreatGrandparent)
                return TryGreatGrandparent(self, other, out label);
            if (def == PawnRelationDefOf.GreatGrandchild)
                return TryGreatGrandchild(self, other, out label);
            if (def == PawnRelationDefOf.GranduncleOrGrandaunt)
                return TryGranduncleOrGrandaunt(self, other, out label);
            if (def == _grandnephewOrGrandniece)
                return TryGrandnephewOrGrandniece(self, other, out label);
            if (def == _cousinOnceRemoved)
                return TryCousinOnceRemoved(self, other, out label);
            if (def == _secondCousin)
                return TrySecondCousin(self, other, out label);
            if (def == _stepparent)
                return TryStepparent(other, out label);
            if (def == _stepchild)
                return TryStepchild(other, out label);
            if (def == _parentInLaw)
                return TryParentInLaw(self, other, out label);
            if (def == _childInLaw)
                return TryChildInLaw(other, out label);
            if (def == _siblingInLaw)
                return TrySiblingInLaw(self, other, out label);
            if (def == PawnRelationDefOf.Spouse)
                return TrySpouse(other, out label);
            if (def == PawnRelationDefOf.Fiance)
                return TryFiance(other, out label);
            if (def == PawnRelationDefOf.Lover)
                return TryLover(other, out label);
            if (def == PawnRelationDefOf.ExSpouse)
                return TryExSpouse(other, out label);
            if (def == PawnRelationDefOf.ExLover)
                return TryExLover(other, out label);
            if (def == PawnRelationDefOf.Kin)
                return TryKeyedGender(other, "BodyFluid.Kin.KinMale", "BodyFluid.Kin.KinFemale", "BodyFluid.Kin.Kin", out label);
            if (def == PawnRelationDefOf.Bond || def == _bonded)
                return TryKeyedGender(other, "BodyFluid.Kin.BondMale", "BodyFluid.Kin.BondFemale", "BodyFluid.Kin.Bond", out label);
        }
        catch (System.Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] ChineseKinshipHelper failed for {def?.defName}: {ex.Message}",
                Gen.HashCombineInt(self.thingIDNumber, other.thingIDNumber ^ (def?.shortHash ?? 0)));
            label = null;
            return false;
        }

        return false;
    }

    /// <summary>
    /// 姻亲 / 远亲（大伯子/姑嫂/岳父母/叔伯姑姨/堂表/侄甥等），排除伴侣与直系父母子女/同胞。
    /// </summary>
    public static bool IsInLawOrExtendedKin(Pawn a, Pawn b)
    {
        if (a == null || b == null || a == b) return false;
        if (LovePartnerRelationUtility.LovePartnerRelationExists(a, b)) return false;
        if (a.relations == null) return false;
        EnsureExtraDefs();
        if (a.relations.DirectRelationExists(PawnRelationDefOf.Parent, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Child, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Sibling, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, b)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Parent, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Child, a))
            return false;

        foreach (PawnRelationDef def in SnapshotRelations(a, b))
        {
            if (def == null) continue;
            if (def == _parentInLaw || def == _childInLaw || def == _siblingInLaw
                || def == _stepparent || def == _stepchild
                || def == PawnRelationDefOf.UncleOrAunt
                || def == PawnRelationDefOf.NephewOrNiece
                || def == PawnRelationDefOf.Cousin
                || def == _cousinOnceRemoved || def == _secondCousin
                || def == PawnRelationDefOf.GranduncleOrGrandaunt
                || def == _grandnephewOrGrandniece
                || def == PawnRelationDefOf.Kin)
                return true;
        }
        return TryGetVirtualInLawLabel(a, b, out _);
    }

    /// <summary>关系显示优先级：伴侣 → 直系血亲 → 旁系/隔代血亲 → 姻亲/继亲 → 前任/宗族/羁绊。</summary>
    static int RelationDisplayTier(PawnRelationDef def)
    {
        if (def == null) return 99;
        if (def == PawnRelationDefOf.Spouse || def == PawnRelationDefOf.Fiance || def == PawnRelationDefOf.Lover)
            return 0;
        if (def == PawnRelationDefOf.Parent || def == PawnRelationDefOf.Child
            || def == PawnRelationDefOf.Sibling || def == PawnRelationDefOf.HalfSibling)
            return 1;
        if (def == PawnRelationDefOf.Grandparent || def == PawnRelationDefOf.Grandchild
            || def == PawnRelationDefOf.GreatGrandparent || def == PawnRelationDefOf.GreatGrandchild
            || def == PawnRelationDefOf.UncleOrAunt || def == PawnRelationDefOf.NephewOrNiece
            || def == PawnRelationDefOf.GranduncleOrGrandaunt || def == _grandnephewOrGrandniece
            || def == PawnRelationDefOf.Cousin || def == _cousinOnceRemoved || def == _secondCousin)
            return 2;
        if (def == _parentInLaw || def == _childInLaw || def == _siblingInLaw
            || def == _stepparent || def == _stepchild)
            return 3;
        return 4;
    }

    /// <summary>按固定层级排序并拼接关系称谓（中文顿号），附加乳亲 / 虚拟姻亲 / 活性契约标签。</summary>
    public static string FormatRelationsString(Pawn self, Pawn other, List<PawnRelationDef> relations, string fallback)
    {
        string text = null;
        if (ShouldApply && self != null && other != null && relations != null && relations.Count > 0)
        {
            bool siblingPartnerComposite = TryComposeSiblingPartnerLabel(self, other, relations, out string composite);
            if (siblingPartnerComposite)
                text = composite;
            var sorted = new List<PawnRelationDef>(relations);
            sorted.Sort((a, b) =>
            {
                int ta = RelationDisplayTier(a);
                int tb = RelationDisplayTier(b);
                if (ta != tb) return ta.CompareTo(tb);
                return (b?.importance ?? 0f).CompareTo(a?.importance ?? 0f);
            });

            for (int i = 0; i < sorted.Count; i++)
            {
                PawnRelationDef def = sorted[i];
                if (def == null) continue;
                if (siblingPartnerComposite
                    && (def == PawnRelationDefOf.Sibling || def == PawnRelationDefOf.HalfSibling
                        || def == PawnRelationDefOf.Spouse || def == PawnRelationDefOf.Lover
                        || def == PawnRelationDefOf.Fiance))
                    continue;
                string piece;
                if (!TryGetChineseRelationLabel(self, other, def, out piece) || string.IsNullOrEmpty(piece))
                {
                    piece = i == 0
                        ? def.GetGenderSpecificLabelCap(other)
                        : def.GetGenderSpecificLabel(other);
                }

                if (string.IsNullOrEmpty(piece))
                    continue;
                if (text != null && text.Contains(piece))
                    continue;
                text = text == null ? piece : text + "、" + piece;
            }
        }
        else
            text = fallback;

        text = AppendExtraKinshipLabels(self, other, string.IsNullOrEmpty(text) ? fallback : text);
        return string.IsNullOrEmpty(text) ? fallback : text;
    }

    /// <summary>附加虚拟姻亲（伯母/婶婶/姑父/舅妈/姨父/妯娌/连襟）、乳亲与活性乳胶契约标签。</summary>
    public static string AppendExtraKinshipLabels(Pawn self, Pawn other, string text)
    {
        if (self == null || other == null) return text;
        string sep = ShouldApply ? "、" : ", ";
        void AddRaw(string lab)
        {
            if (string.IsNullOrEmpty(lab)) return;
            if (!string.IsNullOrEmpty(text) && text.Contains(lab)) return;
            text = string.IsNullOrEmpty(text) ? lab : text + sep + lab;
        }

        if (TryGetVirtualInLawLabel(self, other, out string inLaw))
            AddRaw(inLaw);

        text = AppendMilkKinshipLabels(self, other, text);

        // 活性乳胶契约标签（产主 / 持钥人 / 受锁者）
        AppendLatexContractLabels(self, other, AddRaw);
        return text;
    }

    static void AppendLatexContractLabels(Pawn self, Pawn other, System.Action<string> add)
    {
        if (self?.apparel?.WornApparel != null)
        {
            bool isProducer = false;
            bool isKeyholder = false;
            for (int i = 0; i < self.apparel.WornApparel.Count; i++)
            {
                Apparel a = self.apparel.WornApparel[i];
                if (a?.TryGetComp<Comp_LivingLatexSuit>() != null && a.TryGetComp<Comp_ShowProducer>()?.producer == other)
                    isProducer = true;
                if (AccessGate.HoldsLockedGearKey(other, a))
                    isKeyholder = true;
            }
            if (isProducer) add(T("BodyFluid.Kin.LatexProducer"));
            if (isKeyholder) add(T("BodyFluid.Kin.LatexKeyholder"));
        }
        if (other?.apparel?.WornApparel != null)
        {
            for (int i = 0; i < other.apparel.WornApparel.Count; i++)
            {
                Apparel a = other.apparel.WornApparel[i];
                if (AccessGate.HoldsLockedGearKey(self, a))
                {
                    add(T("BodyFluid.Kin.LatexCaptive"));
                    break;
                }
            }
        }
    }

    /// <summary>点子 C：社交卡悬停多路径宗族称谓详单（重叠血缘/姻亲/乳亲/活性契约逐行拆解）。</summary>
    public static string BuildKinshipTooltipBreakdown(Pawn self, Pawn other)
    {
        if (self == null || other == null || self == other) return null;
        EnsureExtraDefs();
        var lines = new List<string>();
        var rels = new List<PawnRelationDef>();
        foreach (PawnRelationDef d in SnapshotRelations(self, other))
        {
            if (d != null) rels.Add(d);
        }
        rels.Sort((a, b) => RelationDisplayTier(a).CompareTo(RelationDisplayTier(b)));
        for (int i = 0; i < rels.Count; i++)
        {
            string lab;
            if (!ShouldApply || !TryGetChineseRelationLabel(self, other, rels[i], out lab) || string.IsNullOrEmpty(lab))
                lab = rels[i].GetGenderSpecificLabelCap(other);
            if (!string.IsNullOrEmpty(lab) && !lines.Contains(lab))
                lines.Add(lab);
        }

        if (TryGetVirtualInLawLabel(self, other, out string inLaw) && !lines.Contains(inLaw))
            lines.Add(inLaw);

        var gc = BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get();
        if (gc != null)
        {
            if (gc.IsWetNurseOf(other, self))
                AddUnique(lines, T(other.gender == Gender.Female ? "BodyFluid.Kin.WetNurseFemale" : "BodyFluid.Kin.WetNurseMale"));
            if (gc.IsWetNurseOf(self, other))
                AddUnique(lines, T(other.gender == Gender.Female ? "BodyFluid.Kin.MilkDaughter" : "BodyFluid.Kin.MilkSon"));
            if (gc.AreMilkSiblings(self, other))
            {
                bool older = IsOlderThan(other, self);
                AddUnique(lines, T(other.gender == Gender.Female
                    ? (older ? "BodyFluid.Kin.MilkOlderSister" : "BodyFluid.Kin.MilkYoungerSister")
                    : (older ? "BodyFluid.Kin.MilkOlderBrother" : "BodyFluid.Kin.MilkYoungerBrother")));
            }
        }
        AppendLatexContractLabels(self, other, s => AddUnique(lines, s));

        if (lines.Count <= 1) return null;
        var sb = new StringBuilder();
        sb.AppendLine("BodyFluid.Kin.TooltipHeader".Translate());
        for (int i = 0; i < lines.Count; i++)
            sb.AppendLine("  • " + lines[i]);
        return sb.ToString().TrimEnd();
    }

    static void AddUnique(List<string> list, string val)
    {
        if (!string.IsNullOrEmpty(val) && !list.Contains(val))
            list.Add(val);
    }

    /// <summary>虚拟中式姻亲：伯母/婶婶/姑父/舅妈/姨父、妯娌（大嫂/弟媳）、连襟（大姨夫/小姨夫）。</summary>
    public static bool TryGetVirtualInLawLabel(Pawn self, Pawn other, out string label)
    {
        label = null;
        if (self == null || other == null || self == other) return false;

        try
        {
        // 1. 叔伯姑姨的配偶
        List<Pawn> otherSpouses = SnapshotSpouses(other, includeDead: true);
        if (otherSpouses.Count > 0)
        {
            foreach (Pawn sp in otherSpouses)
            {
                if (sp == null || sp == self) continue;
                if (!PawnRelationDefOf.UncleOrAunt.Worker.InRelation(self, sp)) continue;
                Pawn father = self.GetFather();
                Pawn mother = self.GetMother();
                if (father != null && IsSiblingOrHalf(sp, father))
                {
                    if (sp.gender == Gender.Male)
                    {
                        bool older = IsOlderThan(sp, father);
                        label = T(older ? "BodyFluid.Kin.FathersOlderBrothersWife" : "BodyFluid.Kin.FathersYoungerBrothersWife");
                    }
                    else
                        label = T("BodyFluid.Kin.FathersSistersHusband");
                    if (!string.IsNullOrEmpty(label)) return true;
                }
                if (mother != null && IsSiblingOrHalf(sp, mother))
                {
                    label = T(sp.gender == Gender.Male ? "BodyFluid.Kin.MothersBrothersWife" : "BodyFluid.Kin.MothersSistersHusband");
                    if (!string.IsNullOrEmpty(label)) return true;
                }
            }
        }

        // 2. 妯娌（夫之兄弟的妻子）& 连襟（妻之姐妹的丈夫）
        List<Pawn> selfSpouses = SnapshotSpouses(self, includeDead: true);
        if (selfSpouses.Count > 0 && otherSpouses.Count > 0)
        {
            foreach (Pawn mySpouse in selfSpouses)
            {
                if (mySpouse == null) continue;
                foreach (Pawn theirSpouse in otherSpouses)
                {
                    if (theirSpouse == null || theirSpouse == mySpouse || theirSpouse == self) continue;
                    if (!IsSiblingOrHalf(mySpouse, theirSpouse)) continue;
                    bool older = IsOlderThan(theirSpouse, mySpouse);
                    if (mySpouse.gender == Gender.Male && theirSpouse.gender == Gender.Male && other.gender == Gender.Female)
                    {
                        label = T(older ? "BodyFluid.Kin.ZhoLiOlder" : "BodyFluid.Kin.ZhoLiYounger");
                        if (!string.IsNullOrEmpty(label)) return true;
                    }
                    if (mySpouse.gender == Gender.Female && theirSpouse.gender == Gender.Female && other.gender == Gender.Male)
                    {
                        label = T(older ? "BodyFluid.Kin.LianJinOlder" : "BodyFluid.Kin.LianJinYounger");
                        if (!string.IsNullOrEmpty(label)) return true;
                    }
                }
            }
        }
        return false;
        }
        catch (System.Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] ChineseKinshipHelper virtual in-law failed: {ex.Message}",
                Gen.HashCombineInt(self.thingIDNumber, other.thingIDNumber));
            label = null;
            return false;
        }
    }

    static string JoinDual(string a, string b)
    {
        if (string.IsNullOrEmpty(a)) return b;
        if (string.IsNullOrEmpty(b) || a == b) return a;
        string fmt = T("BodyFluid.Kin.DualJoin");
        return string.IsNullOrEmpty(fmt) ? (a + "兼" + b) : string.Format(fmt, a, b);
    }

    /// <summary>附加乳母/乳子/乳兄弟姐妹称谓（中英键）。</summary>
    public static string AppendMilkKinshipLabels(Pawn self, Pawn other, string text)
    {
        if (self == null || other == null) return text;
        var gc = BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get();
        if (gc == null) return text;
        string sep = ShouldApply ? "、" : ", ";
        void Add(string key)
        {
            string lab = key.Translate().ToString();
            if (string.IsNullOrEmpty(lab)) return;
            if (!string.IsNullOrEmpty(text) && text.Contains(lab)) return;
            text = string.IsNullOrEmpty(text) ? lab : text + sep + lab;
        }
        if (gc.IsWetNurseOf(other, self))
            Add(other.gender == Gender.Female ? "BodyFluid.Kin.WetNurseFemale" : "BodyFluid.Kin.WetNurseMale");
        if (gc.IsWetNurseOf(self, other))
            Add(other.gender == Gender.Female ? "BodyFluid.Kin.MilkDaughter" : "BodyFluid.Kin.MilkSon");
        if (gc.AreMilkSiblings(self, other))
        {
            bool otherOlder = other.ageTracker.AgeBiologicalYearsFloat >= self.ageTracker.AgeBiologicalYearsFloat;
            if (other.gender == Gender.Female)
                Add(otherOlder ? "BodyFluid.Kin.MilkOlderSister" : "BodyFluid.Kin.MilkYoungerSister");
            else
                Add(otherOlder ? "BodyFluid.Kin.MilkOlderBrother" : "BodyFluid.Kin.MilkYoungerBrother");
        }
        return text;
    }

    static void EnsureExtraDefs()
    {
        if (_extraDefsResolved)
            return;
        _extraDefsResolved = true;
        _parentInLaw = DefDatabase<PawnRelationDef>.GetNamedSilentFail("ParentInLaw");
        _childInLaw = DefDatabase<PawnRelationDef>.GetNamedSilentFail("ChildInLaw");
        _siblingInLaw = DefDatabase<PawnRelationDef>.GetNamedSilentFail("SiblingInLaw");
        _stepparent = DefDatabase<PawnRelationDef>.GetNamedSilentFail("Stepparent");
        _stepchild = DefDatabase<PawnRelationDef>.GetNamedSilentFail("Stepchild");
        _grandnephewOrGrandniece = DefDatabase<PawnRelationDef>.GetNamedSilentFail("GrandnephewOrGrandniece");
        _cousinOnceRemoved = DefDatabase<PawnRelationDef>.GetNamedSilentFail("CousinOnceRemoved");
        _secondCousin = DefDatabase<PawnRelationDef>.GetNamedSilentFail("SecondCousin");
        _bonded = DefDatabase<PawnRelationDef>.GetNamedSilentFail("Bonded");
    }

    static bool TryParent(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.Father", "BodyFluid.Kin.Mother", null, out label);

    static bool TryChild(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.Son", "BodyFluid.Kin.Daughter", null, out label);

    static bool TrySpouse(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.Husband", "BodyFluid.Kin.Wife", null, out label);

    static bool TryFiance(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.FianceMale", "BodyFluid.Kin.FianceFemale", null, out label);

    static bool TryLover(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.Boyfriend", "BodyFluid.Kin.Girlfriend", "BodyFluid.Kin.Lover", out label);

    static bool TryExSpouse(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.ExHusband", "BodyFluid.Kin.ExWife", null, out label);

    static bool TryExLover(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.ExBoyfriend", "BodyFluid.Kin.ExGirlfriend", "BodyFluid.Kin.ExLover", out label);

    static bool TryStepparent(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.Stepfather", "BodyFluid.Kin.Stepmother", null, out label);

    static bool TryStepchild(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.Stepson", "BodyFluid.Kin.Stepdaughter", null, out label);

    /// <summary>成年同胞 + 恋人/配偶：「兄 · 伴侣」类复合称谓（#1）。</summary>
    public static bool TryComposeSiblingPartnerLabel(Pawn self, Pawn other, List<PawnRelationDef> relations, out string label)
    {
        label = null;
        if (!ShouldApply || self == null || other == null || relations == null) return false;
        if (!BodyFluid.Bond.SiblingBondUtility.IsAdultSiblingRomancePair(self, other)) return false;
        bool hasSib = false;
        bool hasLove = false;
        for (int i = 0; i < relations.Count; i++)
        {
            PawnRelationDef d = relations[i];
            if (d == PawnRelationDefOf.Sibling || d == PawnRelationDefOf.HalfSibling) hasSib = true;
            if (d == PawnRelationDefOf.Spouse || d == PawnRelationDefOf.Lover || d == PawnRelationDefOf.Fiance)
                hasLove = true;
        }
        if (!hasSib || !hasLove) return false;
        if (!TrySibling(self, other, isHalf: relations.Contains(PawnRelationDefOf.HalfSibling), out string sibLab)
            || string.IsNullOrEmpty(sibLab))
            return false;
        string loveLab = T("BodyFluid.Kin.SiblingPartnerSuffix");
        if (string.IsNullOrEmpty(loveLab))
            loveLab = T(other.gender == Gender.Male ? "BodyFluid.Kin.Boyfriend" : "BodyFluid.Kin.Girlfriend");
        string join = T("BodyFluid.Kin.SiblingPartnerJoin");
        label = string.IsNullOrEmpty(join) ? (sibLab + " · " + loveLab) : string.Format(join, sibLab, loveLab);
        return !string.IsNullOrEmpty(label);
    }

    public static bool TryGetSiblingPartnerKeyholderSuffix(Pawn wearer, Pawn holder, out string suffix)
    {
        suffix = null;
        if (!ShouldApply || !BodyFluid.Bond.SiblingBondUtility.IsAdultSiblingRomancePair(wearer, holder))
            return false;
        bool half = PawnRelationDefOf.HalfSibling.Worker.InRelation(wearer, holder)
            && !PawnRelationDefOf.Sibling.Worker.InRelation(wearer, holder);
        return TrySibling(wearer, holder, isHalf: half, out suffix) && !string.IsNullOrEmpty(suffix);
    }

    static bool TrySibling(Pawn self, Pawn other, bool isHalf, out string label)
    {
        bool otherOlder = IsOlderThan(other, self);
        string baseLab;
        if (other.gender == Gender.Male)
            baseLab = T(otherOlder ? "BodyFluid.Kin.OlderBrother" : "BodyFluid.Kin.YoungerBrother");
        else if (other.gender == Gender.Female)
            baseLab = T(otherOlder ? "BodyFluid.Kin.OlderSister" : "BodyFluid.Kin.YoungerSister");
        else
        {
            label = null;
            return false;
        }

        if (isHalf && !string.IsNullOrEmpty(baseLab))
        {
            Pawn sf = self.GetFather(), of = other.GetFather();
            Pawn sm = self.GetMother(), om = other.GetMother();
            bool sameF = sf != null && sf == of;
            bool sameM = sm != null && sm == om;
            string prefix = null;
            if (sameF && !sameM) prefix = T("BodyFluid.Kin.HalfSameFather");
            else if (sameM && !sameF) prefix = T("BodyFluid.Kin.HalfSameMother");
            label = string.IsNullOrEmpty(prefix) ? baseLab : prefix + baseLab;
        }
        else
            label = baseLab;
        return !string.IsNullOrEmpty(label);
    }

    static bool TryGrandparent(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn father = self.GetFather();
        Pawn mother = self.GetMother();
        // Parent 直接关系：InRelation(me, other) ⇔ other 是 me 的父母
        bool paternal = father != null && PawnRelationDefOf.Parent.Worker.InRelation(father, other);
        bool maternal = mother != null && PawnRelationDefOf.Parent.Worker.InRelation(mother, other);
        if (!paternal && !maternal)
            return false;

        string pLab = paternal ? T(other.gender == Gender.Female ? "BodyFluid.Kin.PaternalGrandmother" : "BodyFluid.Kin.PaternalGrandfather") : null;
        string mLab = maternal ? T(other.gender == Gender.Female ? "BodyFluid.Kin.MaternalGrandmother" : "BodyFluid.Kin.MaternalGrandfather") : null;
        label = JoinDual(pLab, mLab);
        return !string.IsNullOrEmpty(label);
    }

    static bool TryGrandchild(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn childLink = FindChildLinkToGrandchild(self, other);
        if (childLink == null)
            return false;
        if (childLink.gender == Gender.Male)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.SonsDaughter" : "BodyFluid.Kin.SonsSon");
            return !string.IsNullOrEmpty(label);
        }
        if (childLink.gender == Gender.Female)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.DaughtersDaughter" : "BodyFluid.Kin.DaughtersSon");
            return !string.IsNullOrEmpty(label);
        }
        return false;
    }

    static Pawn FindChildLinkToGrandchild(Pawn self, Pawn grandchild)
    {
        Pawn mother = grandchild.GetMother();
        if (mother != null && PawnRelationDefOf.Child.Worker.InRelation(self, mother))
            return mother;
        Pawn father = grandchild.GetFather();
        if (father != null && PawnRelationDefOf.Child.Worker.InRelation(self, father))
            return father;
        return null;
    }

    static bool TryUncleOrAunt(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn father = self.GetFather();
        Pawn mother = self.GetMother();
        bool paternal = father != null && IsSiblingOrHalf(other, father);
        bool maternal = mother != null && IsSiblingOrHalf(other, mother);
        if (!paternal && !maternal)
            return false;

        string pLab = null;
        string mLab = null;
        if (paternal)
        {
            bool olderThanFather = IsOlderThan(other, father);
            if (other.gender == Gender.Male)
                pLab = T(olderThanFather ? "BodyFluid.Kin.FathersOlderBrother" : "BodyFluid.Kin.FathersYoungerBrother");
            else if (other.gender == Gender.Female)
                pLab = T(olderThanFather ? "BodyFluid.Kin.FathersOlderSister" : "BodyFluid.Kin.FathersYoungerSister");
        }
        if (maternal)
        {
            if (other.gender == Gender.Male)
                mLab = T("BodyFluid.Kin.MothersBrother");
            else if (other.gender == Gender.Female)
            {
                bool olderThanMother = IsOlderThan(other, mother);
                mLab = T(olderThanMother ? "BodyFluid.Kin.MothersOlderSister" : "BodyFluid.Kin.MothersYoungerSister");
            }
        }
        label = JoinDual(pLab, mLab);
        return !string.IsNullOrEmpty(label);
    }

    static bool TryNephewOrNiece(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn link = FindSiblingLinkToNephew(self, other);
        if (link == null)
            return false;
        if (link.gender == Gender.Male)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.BrothersDaughter" : "BodyFluid.Kin.BrothersSon");
            return !string.IsNullOrEmpty(label);
        }
        if (link.gender == Gender.Female)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.SistersDaughter" : "BodyFluid.Kin.SistersSon");
            return !string.IsNullOrEmpty(label);
        }
        return false;
    }

    static Pawn FindSiblingLinkToNephew(Pawn self, Pawn nephew)
    {
        Pawn mother = nephew.GetMother();
        if (mother != null && IsSiblingOrHalf(self, mother))
            return mother;
        Pawn father = nephew.GetFather();
        if (father != null && IsSiblingOrHalf(self, father))
            return father;
        return null;
    }

    static bool TryCousin(Pawn self, Pawn other, out string label)
    {
        label = null;
        PawnRelationWorker uncleWorker = PawnRelationDefOf.UncleOrAunt.Worker;
        Pawn cousinFather = other.GetFather();
        Pawn cousinMother = other.GetMother();
        Pawn selfFather = self.GetFather();
        Pawn selfMother = self.GetMother();

        bool hasTang = false;
        bool hasBiao = false;
        void CheckLink(Pawn link)
        {
            if (link == null || !uncleWorker.InRelation(self, link)) return;
            if (selfFather != null && link.gender == Gender.Male && IsSiblingOrHalf(link, selfFather))
                hasTang = true;
            else if ((selfFather != null && IsSiblingOrHalf(link, selfFather))
                || (selfMother != null && IsSiblingOrHalf(link, selfMother)))
                hasBiao = true;
        }
        CheckLink(cousinFather);
        CheckLink(cousinMother);

        if (!hasTang && !hasBiao) return false;
        string tLab = null;
        string bLab = null;
        if (hasTang) TryTangBiaoPeer(other, self, isTang: true, out tLab);
        if (hasBiao) TryTangBiaoPeer(other, self, isTang: false, out bLab);
        label = JoinDual(tLab, bLab);
        return !string.IsNullOrEmpty(label);
    }

    /// <summary>父亲的兄弟之子女为堂，其余为表。</summary>
    static bool TryResolveCousinLine(Pawn self, Pawn cousin, out bool isTang)
    {
        isTang = false;
        PawnRelationWorker uncleWorker = PawnRelationDefOf.UncleOrAunt.Worker;
        Pawn cousinFather = cousin.GetFather();
        Pawn cousinMother = cousin.GetMother();
        Pawn link = null;
        if (cousinFather != null && uncleWorker.InRelation(self, cousinFather))
            link = cousinFather;
        else if (cousinMother != null && uncleWorker.InRelation(self, cousinMother))
            link = cousinMother;
        if (link == null)
            return false;

        Pawn selfFather = self.GetFather();
        if (selfFather != null
            && link.gender == Gender.Male
            && IsSiblingOrHalf(link, selfFather))
        {
            isTang = true;
            return true;
        }

        Pawn selfMother = self.GetMother();
        if (selfFather != null && IsSiblingOrHalf(link, selfFather))
            return true;
        if (selfMother != null && IsSiblingOrHalf(link, selfMother))
            return true;
        return false;
    }

    static bool TryTangBiaoPeer(Pawn other, Pawn self, bool isTang, out string label)
    {
        bool otherOlder = IsOlderThan(other, self);
        string key;
        if (isTang)
        {
            if (other.gender == Gender.Male)
                key = otherOlder ? "BodyFluid.Kin.TangOlderBrother" : "BodyFluid.Kin.TangYoungerBrother";
            else if (other.gender == Gender.Female)
                key = otherOlder ? "BodyFluid.Kin.TangOlderSister" : "BodyFluid.Kin.TangYoungerSister";
            else
            {
                label = null;
                return false;
            }
        }
        else
        {
            if (other.gender == Gender.Male)
                key = otherOlder ? "BodyFluid.Kin.BiaoOlderBrother" : "BodyFluid.Kin.BiaoYoungerBrother";
            else if (other.gender == Gender.Female)
                key = otherOlder ? "BodyFluid.Kin.BiaoOlderSister" : "BodyFluid.Kin.BiaoYoungerSister";
            else
            {
                label = null;
                return false;
            }
        }
        label = T(key);
        return !string.IsNullOrEmpty(label);
    }

    static bool TryGreatGrandparent(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn father = self.GetFather();
        Pawn mother = self.GetMother();
        bool paternal = father != null && PawnRelationDefOf.Grandparent.Worker.InRelation(father, other);
        bool maternal = mother != null && PawnRelationDefOf.Grandparent.Worker.InRelation(mother, other);
        if (!paternal && !maternal)
            return false;

        string pLab = paternal ? T(other.gender == Gender.Female ? "BodyFluid.Kin.PaternalGreatGrandmother" : "BodyFluid.Kin.PaternalGreatGrandfather") : null;
        string mLab = maternal ? T(other.gender == Gender.Female ? "BodyFluid.Kin.MaternalGreatGrandmother" : "BodyFluid.Kin.MaternalGreatGrandfather") : null;
        label = JoinDual(pLab, mLab);
        return !string.IsNullOrEmpty(label);
    }

    static bool TryGreatGrandchild(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn grandchildLink = FindGrandchildLinkToGreatGrandchild(self, other);
        if (grandchildLink == null)
            return false;
        Pawn childLink = FindChildLinkToGrandchild(self, grandchildLink);
        if (childLink == null)
            return false;

        if (childLink.gender == Gender.Male)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.GreatGranddaughterViaSon" : "BodyFluid.Kin.GreatGrandsonViaSon");
            return !string.IsNullOrEmpty(label);
        }
        if (childLink.gender == Gender.Female)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.GreatGranddaughterViaDaughter" : "BodyFluid.Kin.GreatGrandsonViaDaughter");
            return !string.IsNullOrEmpty(label);
        }
        return false;
    }

    static Pawn FindGrandchildLinkToGreatGrandchild(Pawn self, Pawn greatGrandchild)
    {
        Pawn mother = greatGrandchild.GetMother();
        if (mother != null && PawnRelationDefOf.Grandchild.Worker.InRelation(self, mother))
            return mother;
        Pawn father = greatGrandchild.GetFather();
        if (father != null && PawnRelationDefOf.Grandchild.Worker.InRelation(self, father))
            return father;
        return null;
    }

    static bool TryGranduncleOrGrandaunt(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn father = self.GetFather();
        Pawn mother = self.GetMother();
        string pLab = null;
        string mLab = null;

        if (father != null)
        {
            foreach (Pawn gp in new[] { father.GetFather(), father.GetMother() })
            {
                if (gp == null || !IsSiblingOrHalf(other, gp)) continue;
                if (other.gender == Gender.Male)
                    pLab = T(IsOlderThan(other, gp) ? "BodyFluid.Kin.PaternalGranduncleOlder" : "BodyFluid.Kin.PaternalGranduncleYounger");
                else if (other.gender == Gender.Female)
                    pLab = T("BodyFluid.Kin.PaternalGrandaunt");
                break;
            }
        }
        if (mother != null)
        {
            foreach (Pawn gp in new[] { mother.GetFather(), mother.GetMother() })
            {
                if (gp == null || !IsSiblingOrHalf(other, gp)) continue;
                if (other.gender == Gender.Male)
                    mLab = T("BodyFluid.Kin.MaternalGranduncle");
                else if (other.gender == Gender.Female)
                    mLab = T("BodyFluid.Kin.MaternalGrandaunt");
                break;
            }
        }

        if (string.IsNullOrEmpty(pLab) && string.IsNullOrEmpty(mLab)) return false;
        label = JoinDual(pLab, mLab);
        return !string.IsNullOrEmpty(label);
    }

    static Pawn FindGrandparentSiblingLink(Pawn self, Pawn granduncle)
    {
        Pawn father = self.GetFather();
        if (father != null)
        {
            Pawn ff = father.GetFather();
            if (ff != null && IsSiblingOrHalf(granduncle, ff))
                return ff;
            Pawn fm = father.GetMother();
            if (fm != null && IsSiblingOrHalf(granduncle, fm))
                return fm;
        }
        Pawn mother = self.GetMother();
        if (mother != null)
        {
            Pawn mf = mother.GetFather();
            if (mf != null && IsSiblingOrHalf(granduncle, mf))
                return mf;
            Pawn mm = mother.GetMother();
            if (mm != null && IsSiblingOrHalf(granduncle, mm))
                return mm;
        }
        return null;
    }

    static bool IsPaternalGrandparent(Pawn self, Pawn gp)
    {
        Pawn father = self.GetFather();
        return father != null && PawnRelationDefOf.Parent.Worker.InRelation(father, gp);
    }

    static bool IsMaternalGrandparent(Pawn self, Pawn gp)
    {
        Pawn mother = self.GetMother();
        return mother != null && PawnRelationDefOf.Parent.Worker.InRelation(mother, gp);
    }

    static bool TryGrandnephewOrGrandniece(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn nephewLink = FindNephewLinkToGrandnephew(self, other);
        if (nephewLink == null)
            return false;
        Pawn siblingLink = FindSiblingLinkToNephew(self, nephewLink);
        if (siblingLink == null)
            return false;

        if (siblingLink.gender == Gender.Male)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.BrothersGranddaughter" : "BodyFluid.Kin.BrothersGrandson");
            return !string.IsNullOrEmpty(label);
        }
        if (siblingLink.gender == Gender.Female)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.SistersGranddaughter" : "BodyFluid.Kin.SistersGrandson");
            return !string.IsNullOrEmpty(label);
        }
        return false;
    }

    static Pawn FindNephewLinkToGrandnephew(Pawn self, Pawn grandnephew)
    {
        Pawn mother = grandnephew.GetMother();
        if (mother != null && PawnRelationDefOf.NephewOrNiece.Worker.InRelation(self, mother))
            return mother;
        Pawn father = grandnephew.GetFather();
        if (father != null && PawnRelationDefOf.NephewOrNiece.Worker.InRelation(self, father))
            return father;
        return null;
    }

    static bool TryCousinOnceRemoved(Pawn self, Pawn other, out string label)
    {
        label = null;
        PawnRelationWorker cousinWorker = PawnRelationDefOf.Cousin.Worker;
        Pawn otherMother = other.GetMother();
        Pawn otherFather = other.GetFather();

        // 堂/表兄弟姐妹的子女 → 侄辈
        Pawn cousinParent = null;
        if (otherMother != null && cousinWorker.InRelation(self, otherMother))
            cousinParent = otherMother;
        else if (otherFather != null && cousinWorker.InRelation(self, otherFather))
            cousinParent = otherFather;

        if (cousinParent != null)
        {
            if (!TryResolveCousinLine(self, cousinParent, out bool isTang))
                return false;
            if (isTang)
            {
                label = T(other.gender == Gender.Female ? "BodyFluid.Kin.TangNiece" : "BodyFluid.Kin.TangNephew");
                return !string.IsNullOrEmpty(label);
            }
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.BiaoNiece" : "BodyFluid.Kin.BiaoNephew");
            return !string.IsNullOrEmpty(label);
        }

        // 叔伯祖姑婆的子女 → 与父母同辈
        PawnRelationWorker granduncleWorker = PawnRelationDefOf.GranduncleOrGrandaunt.Worker;
        Pawn guParent = null;
        if (otherMother != null && granduncleWorker.InRelation(self, otherMother))
            guParent = otherMother;
        else if (otherFather != null && granduncleWorker.InRelation(self, otherFather))
            guParent = otherFather;
        if (guParent == null)
            return false;

        Pawn gpLink = FindGrandparentSiblingLink(self, guParent);
        if (gpLink == null)
            return false;
        bool paternal = IsPaternalGrandparent(self, gpLink);
        bool maternal = IsMaternalGrandparent(self, gpLink);
        if (paternal == maternal)
            return false;

        // 父系祖父的兄弟之子女为堂；其余按表
        bool tangFromGranduncle = false;
        if (paternal)
        {
            Pawn paternalGf = self.GetFather()?.GetFather();
            if (paternalGf != null && guParent.gender == Gender.Male && IsSiblingOrHalf(guParent, paternalGf))
                tangFromGranduncle = true;
        }

        // 母系用母亲年龄比大小；父系用父亲（与堂表伯叔所在一侧对齐）
        Pawn ageRef = maternal
            ? (self.GetMother() ?? self.GetFather() ?? self)
            : (self.GetFather() ?? self.GetMother() ?? self);
        bool otherOlder = IsOlderThan(other, ageRef);
        if (tangFromGranduncle)
        {
            if (other.gender == Gender.Male)
                label = T(otherOlder ? "BodyFluid.Kin.TangOlderUncle" : "BodyFluid.Kin.TangYoungerUncle");
            else if (other.gender == Gender.Female)
                label = T("BodyFluid.Kin.TangAunt");
            else
                return false;
        }
        else
        {
            if (other.gender == Gender.Male)
                label = T(otherOlder ? "BodyFluid.Kin.BiaoOlderUncle" : "BodyFluid.Kin.BiaoYoungerUncle");
            else if (other.gender == Gender.Female)
                label = T("BodyFluid.Kin.BiaoAunt");
            else
                return false;
        }
        return !string.IsNullOrEmpty(label);
    }

    static bool TrySecondCousin(Pawn self, Pawn other, out string label)
    {
        bool otherOlder = IsOlderThan(other, self);
        if (other.gender == Gender.Male)
            label = T(otherOlder ? "BodyFluid.Kin.SecondCousinOlderBrother" : "BodyFluid.Kin.SecondCousinYoungerBrother");
        else if (other.gender == Gender.Female)
            label = T(otherOlder ? "BodyFluid.Kin.SecondCousinOlderSister" : "BodyFluid.Kin.SecondCousinYoungerSister");
        else
        {
            label = null;
            return false;
        }
        return !string.IsNullOrEmpty(label);
    }

    static bool TryParentInLaw(Pawn self, Pawn other, out string label)
    {
        label = null;
        Pawn spouse = FindSpouseWhoseParentIs(self, other);
        if (spouse == null)
            return false;
        if (spouse.gender == Gender.Male)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.HusbandMother" : "BodyFluid.Kin.HusbandFather");
            return !string.IsNullOrEmpty(label);
        }
        if (spouse.gender == Gender.Female)
        {
            label = T(other.gender == Gender.Female ? "BodyFluid.Kin.WifeMother" : "BodyFluid.Kin.WifeFather");
            return !string.IsNullOrEmpty(label);
        }
        return false;
    }

    static Pawn FindSpouseWhoseParentIs(Pawn self, Pawn parentInLaw)
    {
        List<Pawn> spouses = SnapshotSpouses(self, includeDead: true);
        if (spouses.Count == 0)
            return null;
        PawnRelationWorker parentWorker = PawnRelationDefOf.Parent.Worker;
        foreach (Pawn spouse in spouses)
        {
            if (spouse != null && parentWorker.InRelation(spouse, parentInLaw))
                return spouse;
        }
        return null;
    }

    static bool TryChildInLaw(Pawn other, out string label) =>
        TryKeyedGender(other, "BodyFluid.Kin.SonInLaw", "BodyFluid.Kin.DaughterInLaw", null, out label);

    static bool TrySiblingInLaw(Pawn self, Pawn other, out string label)
    {
        label = null;

        // 方向 A：我的配偶的兄弟姐妹 → 大伯子/小叔子/大舅子/小姨子等
        Pawn spouse = FindSpouseWhoseSiblingIs(self, other);
        if (spouse != null)
        {
            bool otherOlderThanSpouse = IsOlderThan(other, spouse);
            if (spouse.gender == Gender.Male)
            {
                if (other.gender == Gender.Male)
                    label = T(otherOlderThanSpouse ? "BodyFluid.Kin.HusbandOlderBrother" : "BodyFluid.Kin.HusbandYoungerBrother");
                else if (other.gender == Gender.Female)
                    label = T(otherOlderThanSpouse ? "BodyFluid.Kin.HusbandOlderSister" : "BodyFluid.Kin.HusbandYoungerSister");
                else
                    return false;
            }
            else if (spouse.gender == Gender.Female)
            {
                if (other.gender == Gender.Male)
                    label = T(otherOlderThanSpouse ? "BodyFluid.Kin.WifeOlderBrother" : "BodyFluid.Kin.WifeYoungerBrother");
                else if (other.gender == Gender.Female)
                    label = T(otherOlderThanSpouse ? "BodyFluid.Kin.WifeOlderSister" : "BodyFluid.Kin.WifeYoungerSister");
                else
                    return false;
            }
            else
                return false;
            return !string.IsNullOrEmpty(label);
        }

        // 方向 B：我的兄弟姐妹的配偶 → 嫂子/弟媳/姐夫/妹夫
        Pawn sib = FindSiblingWhoseSpouseIs(self, other);
        if (sib == null)
            return false;

        bool sibOlder = IsOlderThan(sib, self);
        if (other.gender == Gender.Male)
            label = T(sibOlder ? "BodyFluid.Kin.OlderSistersHusband" : "BodyFluid.Kin.YoungerSistersHusband");
        else if (other.gender == Gender.Female)
            label = T(sibOlder ? "BodyFluid.Kin.OlderBrothersWife" : "BodyFluid.Kin.YoungerBrothersWife");
        else
            return false;
        return !string.IsNullOrEmpty(label);
    }

    static Pawn FindSpouseWhoseSiblingIs(Pawn self, Pawn siblingInLaw)
    {
        List<Pawn> spouses = SnapshotSpouses(self, includeDead: true);
        if (spouses.Count == 0)
            return null;
        foreach (Pawn spouse in spouses)
        {
            if (spouse != null && IsSiblingOrHalf(spouse, siblingInLaw))
                return spouse;
        }
        return null;
    }

    /// <summary>other 是我某位兄弟姐妹的配偶时，返回那位兄弟姐妹。</summary>
    static Pawn FindSiblingWhoseSpouseIs(Pawn self, Pawn siblingInLawSpouse)
    {
        List<Pawn> spouses = SnapshotSpouses(siblingInLawSpouse, includeDead: true);
        if (spouses.Count == 0)
            return null;
        foreach (Pawn otherSpouse in spouses)
        {
            if (otherSpouse != null && IsSiblingOrHalf(self, otherSpouse))
                return otherSpouse;
        }
        return null;
    }

    static bool TryKeyedGender(Pawn other, string maleKey, string femaleKey, string neuterKey, out string label)
    {
        if (other.gender == Gender.Male)
            label = T(maleKey);
        else if (other.gender == Gender.Female)
            label = T(femaleKey);
        else
            label = string.IsNullOrEmpty(neuterKey) ? null : T(neuterKey);
        return !string.IsNullOrEmpty(label);
    }

    static bool IsSiblingOrHalf(Pawn a, Pawn b)
    {
        if (a == null || b == null || a == b)
            return false;
        return PawnRelationDefOf.Sibling.Worker.InRelation(a, b)
            || PawnRelationDefOf.HalfSibling.Worker.InRelation(a, b);
    }

    /// <summary>
    /// other 是否比 reference 年长。生物年龄相同则用 thingIDNumber（较小视为年长）。
    /// </summary>
    static bool IsOlderThan(Pawn other, Pawn reference)
    {
        if (other?.ageTracker == null || reference?.ageTracker == null)
            return other != null && reference != null && other.thingIDNumber < reference.thingIDNumber;

        long otherTicks = other.ageTracker.AgeBiologicalTicks;
        long refTicks = reference.ageTracker.AgeBiologicalTicks;
        if (otherTicks != refTicks)
            return otherTicks > refTicks;
        return other.thingIDNumber < reference.thingIDNumber;
    }

    /// <summary>复制配偶列表，避免 UI 绘制期间 DirectRelations 被改写导致枚举崩溃。</summary>
    static List<Pawn> SnapshotSpouses(Pawn pawn, bool includeDead)
    {
        var result = new List<Pawn>();
        List<DirectPawnRelation> rels = pawn?.relations?.DirectRelations;
        if (rels == null)
            return result;
        try
        {
            int count = rels.Count;
            for (int i = 0; i < count && i < rels.Count; i++)
            {
                DirectPawnRelation rel = rels[i];
                if (rel?.def != PawnRelationDefOf.Spouse || rel.otherPawn == null)
                    continue;
                if (!includeDead && rel.otherPawn.Dead)
                    continue;
                if (!result.Contains(rel.otherPawn))
                    result.Add(rel.otherPawn);
            }
        }
        catch (System.Exception)
        {
            // Character Editor 等界面可能在绘制社交卡时改写关系表。
        }
        return result;
    }

    static List<PawnRelationDef> SnapshotRelations(Pawn self, Pawn other)
    {
        var result = new List<PawnRelationDef>();
        if (self == null || other == null)
            return result;
        try
        {
            foreach (PawnRelationDef def in self.GetRelations(other))
            {
                if (def != null)
                    result.Add(def);
            }
        }
        catch (System.Exception)
        {
        }
        return result;
    }

    static string T(string key)
    {
        if (string.IsNullOrEmpty(key))
            return null;
        TaggedString translated = key.Translate();
        string s = translated.Resolve();
        if (string.IsNullOrEmpty(s) || s == key)
            return null;
        return s;
    }
}
