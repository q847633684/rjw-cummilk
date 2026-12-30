using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.KCD;
    public class StatPart_PiercingChainWork : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || req.Thing is not Pawn pawn) return;
            float chain = PiercingEffectRules.ChainWorkPenaltyTotal(pawn);
            float nipple = PiercingEffectRules.NippleJewelryWorkPenalty(pawn);
            val *= 1f + chain + nipple;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || req.Thing is not Pawn pawn) return null;
            float chain = PiercingEffectRules.ChainWorkPenaltyTotal(pawn);
            float nipple = PiercingEffectRules.NippleJewelryWorkPenalty(pawn);
            float total = chain + nipple;
            if (total >= -0.0001f) return null;
            return "BodyFluid.KCD.PiercingChainWorkPenalty.Stat".Translate(total.ToStringPercentSigned());
        }
    }

    public class StatPart_PiercingChainMove : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || req.Thing is not Pawn pawn) return;
            float move = PiercingEffectRules.ChainMovePenaltyTotal(pawn);
            if (move < -0.0001f) val *= 1f + move;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || req.Thing is not Pawn pawn) return null;
            float move = PiercingEffectRules.ChainMovePenaltyTotal(pawn);
            if (move >= -0.0001f) return null;
            return "BodyFluid.KCD.PiercingChainMovePenalty.Stat".Translate(move.ToStringPercentSigned());
        }
    }

    public class StatPart_PiercingVchChainMelee : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || req.Thing is not Pawn pawn) return;
            float melee = PiercingEffectRules.VchChainMeleePenaltyTotal(pawn);
            if (melee < -0.0001f) val *= 1f + melee;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || req.Thing is not Pawn pawn) return null;
            float melee = PiercingEffectRules.VchChainMeleePenaltyTotal(pawn);
            if (melee >= -0.0001f) return null;
            return "BodyFluid.KCD.PiercingVchChainMeleePenalty.Stat".Translate(melee.ToStringPercentSigned());
        }
    }
