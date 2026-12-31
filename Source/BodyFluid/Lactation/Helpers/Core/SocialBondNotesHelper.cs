using System.Collections.Generic;
using System.Text;
using BodyFluid.Bond;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// 社交栏统一备注（兼容 RimHUD：不占 Health/左下角面板，复用 SocialCardUtility.GetRelationsString 与 GetPawnRowTooltip）。
/// 行内仅放短标签，细节全部收在悬停 Tooltip 中。
/// </summary>
internal static class SocialBondNotesHelper
{
    public static string AppendRowShortTags(Pawn self, Pawn other, string current)
    {
        if (self == null || other == null || self == other) return current;
        string text = current ?? string.Empty;

        void AddTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return;
            if (text.Contains(tag)) return;
            text = string.IsNullOrEmpty(text) ? tag : text + ", " + tag;
        }

        if (SiblingBondUtility.TryGetAdultSiblingPartner(self, out Pawn sp) && sp == other
            && SiblingBondState.GetStage(self, other) >= SiblingBondStage.Contracted)
        {
            AddTag("BodyFluid.Social.TagMutualLock".Translate());
        }

        LatexMutualTier mutualTier = LatexDualResonanceHelper.GetMutualTier(self, out Pawn mutualPartner, out _);
        bool isMutualPartner = mutualTier != LatexMutualTier.None && mutualPartner == other;

        if (CatheterLinkUtility.TryGetActiveLink(self, out Pawn linkPartner) && linkPartner == other)
        {
            AddTag("BodyFluid.Social.TagCatheterLinked".Translate());
        }
        else if (isMutualPartner && CatheterLinkUtility.IsAutoLinkPaused(self))
        {
            AddTag("BodyFluid.Social.TagCatheterPaused".Translate());
        }

        if (isMutualPartner)
        {
            AddTag(mutualTier == LatexMutualTier.NeuralResonance
                ? "BodyFluid.Social.TagNeuralResonance".Translate()
                : "BodyFluid.Social.TagPhysicalMutual".Translate());
        }

        return text;
    }

    public static string BuildSocialTooltipNotes(Pawn self, Pawn other)
    {
        if (self == null || other == null || self == other) return null;
        var lines = new List<string>(6);

        // 1. 双生契约 / 互锁
        if (SiblingBondUtility.TryGetAdultSiblingPartner(self, out Pawn sp) && sp == other
            && SiblingBondState.GetStage(self, other) >= SiblingBondStage.Contracted)
        {
            bool empathy = SiblingBondState.DeepEmpathyEnabled(self, other);
            lines.Add(empathy
                ? "BodyFluid.Social.NoteMutualLockEmpathy".Translate()
                : "BodyFluid.Social.NoteMutualLock".Translate());
        }

        // 2. 导尿管互连 / 流向 / 暂停
        LatexMutualTier mutualTier = LatexDualResonanceHelper.GetMutualTier(self, out Pawn mutualPartner, out _);
        bool isMutualPartner = mutualTier != LatexMutualTier.None && mutualPartner == other;

        if (CatheterLinkUtility.TryGetActiveLink(self, out Pawn linkPartner) && linkPartner == other)
        {
            lines.Add("BodyFluid.Social.NoteCatheterFlow".Translate(CatheterLinkUtility.FlowModeLabel(self, other)));
        }
        else if (isMutualPartner && CatheterLinkUtility.IsAutoLinkPaused(self))
        {
            lines.Add("BodyFluid.Social.NoteCatheterPaused".Translate());
        }

        // 3. 钥匙持有与远程控制权
        if (self.apparel?.WornApparel != null)
        {
            var heldGear = new List<string>(3);
            var worn = self.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null || !AccessGate.HoldsLockedGearKey(other, ap)) continue;
                if (heldGear.Count < 3) heldGear.Add(ap.LabelShort);
            }
            if (heldGear.Count > 0)
                lines.Add("BodyFluid.Social.NoteOtherHoldsKeys".Translate(string.Join("、", heldGear)));
        }
        if (LatexAssimilationSystem.CanProducerRemoteControl(other, self))
            lines.Add("BodyFluid.Social.NoteOtherRemoteControl".Translate());
        if (LatexAssimilationSystem.CanProducerRemoteControl(self, other))
            lines.Add("BodyFluid.Social.NoteSelfRemoteControl".Translate());

        // 4. 乳胶共鸣层级 & 太极双修
        if (isMutualPartner)
        {
            lines.Add(mutualTier == LatexMutualTier.NeuralResonance
                ? "BodyFluid.Social.NoteTierNeural".Translate()
                : "BodyFluid.Social.NoteTierPhysical".Translate());
        }
        if (BioTaijiResonanceSystem.IsEnabled)
        {
            DualContractKind contract = BioTaijiResonanceSystem.ResolveContract(self, out Pawn bp);
            if (contract != DualContractKind.None && bp == other
                && BioTaijiResonanceSystem.TryGetRecord(self, out BioTaijiRecord bRec) && bRec != null)
            {
                string tierStr = BioTaijiResonanceSystem.TierLabel(bRec.tier, contract == DualContractKind.TwinOrigin);
                string zoneStr = BioTaijiResonanceSystem.ZoneLabel(BioTaijiResonanceSystem.ClassifyZoneForPawn(self, bRec.yinYang));
                lines.Add("BodyFluid.Social.NoteBioTaiji".Translate(tierStr, zoneStr));
            }
        }

        // 5. 体液白名单
        var milk = self.Comp_BodyFluidMilkable();
        if (milk != null)
        {
            var perms = new List<string>(5);
            if (milk.allowedSucklers != null && milk.allowedSucklers.Contains(other))
                perms.Add("BodyFluid.Social.PermSuckle".Translate());
            if (milk.allowedHandMilkers != null && milk.allowedHandMilkers.Contains(other))
                perms.Add("BodyFluid.Social.PermHandMilk".Translate());
            if (milk.allowedMachineMilkers != null && milk.allowedMachineMilkers.Contains(other))
                perms.Add("BodyFluid.Social.PermMachineMilk".Translate());
            if (milk.allowedConsumers != null && milk.allowedConsumers.Contains(other))
                perms.Add("BodyFluid.Social.PermMilkConsume".Translate());
            if (milk.allowedCumConsumers != null && milk.allowedCumConsumers.Contains(other))
                perms.Add("BodyFluid.Social.PermCumConsume".Translate());
            if (perms.Count > 0)
                lines.Add("BodyFluid.Social.NoteWhitelist".Translate(string.Join(" / ", perms)));
        }

        if (lines.Count == 0) return null;
        var sb = new StringBuilder();
        sb.AppendLine("BodyFluid.Social.TooltipHeader".Translate());
        for (int i = 0; i < lines.Count; i++)
            sb.AppendLine("  • " + lines[i]);
        return sb.ToString().TrimEnd();
    }
}
