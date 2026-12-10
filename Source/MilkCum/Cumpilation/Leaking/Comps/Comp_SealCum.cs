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
using Cumpilation;
using Cumpilation.Gathering;

namespace Cumpilation.Leaking
{
    public class Comp_SealCum : ThingComp
    {
        private CompProperties_SealCum Props => (CompProperties_SealCum)props;
        private bool cumSealed = false;
        private bool canDeflate = true;
        private static readonly CachedTexture Icon1 = new CachedTexture("UI/Plug");
        private static readonly CachedTexture Icon2 = new CachedTexture("UI/DeflateAllowed");
        private static readonly CachedTexture Icon3 = new CachedTexture("UI/DeflateForbidden");

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref cumSealed, "cumSealed", false);
            Scribe_Values.Look(ref canDeflate, "canDeflate", true);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                yield return gizmo;
            }
            // 塞住/允许泄精仅通过奶表格操作，不再在选中小人时的 Gizmo 栏显示
        }

        public bool CanDeflate()
        {
            if (BlocksLeakByChastity()) return false;
            return canDeflate;
        }

        /// <summary>AI/派工：允许泄精 + GenitalAccess（封精钥 / 关吸精泵）。</summary>
        public bool CanStartDeflateJob()
        {
            if (!canDeflate) return false;
            return parent is Pawn p
                && MilkCum.Milk.Helpers.GenitalAccess.Can(MilkCum.Milk.Helpers.GenitalAccessKind.Deflate, p, p, out _);
        }

        public void SetSealed(bool value) { cumSealed = value; }
        public void SetCanDeflate(bool value) { canDeflate = value; }

        public bool PlayerControlled
        {
            get
            {
                Pawn pawn = (Pawn)parent;
                if (pawn.IsColonist)
                {
                    if (pawn.HostFaction != null)
                    {
                        return pawn.IsSlave;
                    }
                    return true;
                }
                return false;
            }
        }

        /// <summary>玩家切换的塞住状态（表格 UI）；不含 RJW 贞操带。</summary>
        public bool IsSealed() => canSeal() && cumSealed;

        /// <summary>塞住或封精（贞操带 / 带锁吸精泵关）：禁止泄精 / 抑制漏精。</summary>
        public bool IsEffectivelySealed() => IsSealed() || BlocksLeakByChastity();

        bool BlocksLeakByChastity()
            => parent is Pawn p && MilkCum.RJW.RjwBondageHelper.WearingGenitalChastity(p);

        public bool canSeal()
        {
            Pawn pawn = (Pawn)parent;

            if (pawn.Dead || !PlayerControlled)
            {
                return false;
            }

            var GenitalBPR = Genital_Helper.get_genitalsBPR(pawn);
            IEnumerable<ISexPartHediff> vaginas = Genital_Helper.get_PartsHediffList(pawn, GenitalBPR).Where(x => Genital_Helper.is_vagina(x)).Cast<ISexPartHediff>();
            if (!vaginas.Any())
            {
                return false;
            }

            if (!vaginas.Any(v => !v.Def.partTags.Contains("Resizable")))
            {
                return true;
            }

            if (pawn.health.hediffSet.HasHediff(DefOfs.Cumpilation_Sealed))
            {
                return true;
            }

            return false;
        }

    }
}
