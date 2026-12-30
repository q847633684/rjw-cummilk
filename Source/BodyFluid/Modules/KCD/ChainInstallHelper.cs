using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.KCD;
    public static class ChainInstallHelper
    {
        public static bool TryApplyRoute(Pawn pawn, ChainRouteKind route, ThingDef jewelryDef, ThingDef stuff, QualityCategory quality,
            Pawn crafter = null, Pawn installer = null)
        {
            if (pawn?.health?.hediffSet == null || jewelryDef == null) return false;

            switch (route)
            {
                case ChainRouteKind.NipplesBoth:
                    return LinkNipples(pawn, jewelryDef, stuff, quality, NipplePierceSide.Both, null, crafter, installer);
                case ChainRouteKind.NippleLeft:
                    return LinkNipples(pawn, jewelryDef, stuff, quality, NipplePierceSide.Left, null, crafter, installer);
                case ChainRouteKind.NippleRight:
                    return LinkNipples(pawn, jewelryDef, stuff, quality, NipplePierceSide.Right, null, crafter, installer);
                case ChainRouteKind.NipplesAndVch:
                {
                    Hediff_Piercing vch = FindPiercingDef(pawn, "KCD_Piercing_VCH");
                    return LinkNipples(pawn, jewelryDef, stuff, quality, NipplePierceSide.Both, vch, crafter, installer);
                }
                default:
                    return false;
            }
        }

        static bool LinkNipples(Pawn pawn, ThingDef jewelryDef, ThingDef stuff, QualityCategory quality,
            NipplePierceSide needSide, Hediff_Piercing extra, Pawn crafter = null, Pawn installer = null)
        {
            Hediff_Piercing nipple = FindPiercingDef(pawn, "KCD_Piercing_Nipple");
            if (nipple == null || !RouteMatchesNipple(nipple, needSide)) return false;
            if (!PiercingJewelryHelper.CanInstallOnPiercing(pawn, nipple, jewelryDef, allowFreshPermanent: true))
                return false;
            if (extra != null && !PiercingJewelryHelper.CanInstallOnPiercing(pawn, extra, jewelryDef, allowFreshPermanent: true))
                return false;

            int group = NextChainGroupId(pawn);
            int nippleHoles = needSide == NipplePierceSide.Both ? 2 : 1;
            nipple.SetJewelry(jewelryDef, stuff, quality, nippleHoles, crafter, installer);
            nipple.SetChainGroup(group, isPrimary: true);
            nipple.SetChainRouteHoles(0, nippleHoles);

            if (extra != null)
            {
                extra.SetChainGroup(group, isPrimary: false);
                extra.SetChainRouteHoles(nippleHoles, 1);
                extra.MirrorChainJewelryFrom(nipple);
            }

            return true;
        }

        static bool RouteMatchesNipple(Hediff_Piercing nipple, NipplePierceSide need)
        {
            if (need == NipplePierceSide.Both) return nipple.NippleSides == NipplePierceSide.Both;
            if (need == NipplePierceSide.Left)
                return nipple.NippleSides == NipplePierceSide.Left || nipple.NippleSides == NipplePierceSide.Both;
            if (need == NipplePierceSide.Right)
                return nipple.NippleSides == NipplePierceSide.Right || nipple.NippleSides == NipplePierceSide.Both;
            return false;
        }

        /// <summary>
        /// Chain groups are pawn-local. Allocate from the highest id already on this pawn so a
        /// load cannot collide with groups restored from the save.
        /// </summary>
        static int NextChainGroupId(Pawn pawn)
        {
            int max = 0;
            List<Hediff> list = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is Hediff_Piercing p && p.ChainGroupId > max)
                    max = p.ChainGroupId;
            }
            return max + 1;
        }

        public static void ClearChainGroup(Hediff_Piercing primary)
        {
            if (primary?.pawn?.health?.hediffSet == null || primary.ChainGroupId == 0) return;
            int gid = primary.ChainGroupId;
            List<Hediff> list = primary.pawn.health.hediffSet.hediffs;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is Hediff_Piercing p && p.ChainGroupId == gid)
                    p.ClearChainGroup();
            }
        }

        public static Hediff_Piercing FindPiercingDef(Pawn pawn, string hediffDefName)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(hediffDefName);
            if (def == null || pawn?.health?.hediffSet == null) return null;
            List<Hediff> list = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].def == def && list[i] is Hediff_Piercing p) return p;
            }
            return null;
        }

        public static bool RouteAvailable(Pawn pawn, ChainRouteKind route, ThingDef chain)
        {
            if (pawn == null || chain == null) return false;
            switch (route)
            {
                case ChainRouteKind.NipplesBoth:
                    return NippleReady(pawn, NipplePierceSide.Both, chain, null);
                case ChainRouteKind.NippleLeft:
                    return NippleReady(pawn, NipplePierceSide.Left, chain, null);
                case ChainRouteKind.NippleRight:
                    return NippleReady(pawn, NipplePierceSide.Right, chain, null);
                case ChainRouteKind.NipplesAndVch:
                {
                    Hediff_Piercing vch = FindPiercingDef(pawn, "KCD_Piercing_VCH");
                    return vch != null
                           && PiercingJewelryHelper.CanInstallOnPiercing(pawn, vch, chain, allowFreshPermanent: true)
                           && NippleReady(pawn, NipplePierceSide.Both, chain, vch);
                }
                default:
                    return false;
            }
        }

        static bool NippleReady(Pawn pawn, NipplePierceSide side, ThingDef chain, Hediff_Piercing vchDup)
        {
            Hediff_Piercing nipple = FindPiercingDef(pawn, "KCD_Piercing_Nipple");
            if (nipple == null || !RouteMatchesNipple(nipple, side)) return false;
            return PiercingJewelryHelper.CanInstallOnPiercing(pawn, nipple, chain, allowFreshPermanent: true);
        }
    }
