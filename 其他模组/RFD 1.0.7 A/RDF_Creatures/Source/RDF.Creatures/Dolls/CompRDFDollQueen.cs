using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFDollQueen : CompProperties
    {
        public CompProperties_RDFDollQueen() { compClass = typeof(CompRDFDollQueen); }
    }

    public class CompRDFDollQueen : ThingComp
    {
        private const int BaseProductionTicks = 2 * GenDate.TicksPerDay;
        private const int RJWBoostDurationTicks = 2 * GenDate.TicksPerDay;
        private const float RJWProductionMultiplier = 4f;
        private const int RareTickInterval = 250;

        private string anatomyStatus = "RDF anatomy: not checked yet";
        private float broodProgress;
        private int acceleratedUntilTick;
        private int nextPartnerSeekTick;
        private int lastRJWInteractionTick = -1;
        private Pawn Pawn => parent as Pawn;

        public override void PostPostMake()
        {
            base.PostPostMake();
            Configure();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            Configure();
            // Do not wait for the first rare tick: dev-spawned/wild dolls should
            // attach to a Queen immediately when she appears on the map.
            TryLinkAvailableDolls();
            if (!respawningAfterLoad && Find.TickManager != null && nextPartnerSeekTick <= 0)
                nextPartnerSeekTick = Find.TickManager.TicksGame + Rand.RangeInclusive(2500, 6000);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref broodProgress, "rdfQueenBroodProgress", 0f);
            Scribe_Values.Look(ref acceleratedUntilTick, "rdfQueenBroodAcceleratedUntilTick", 0);
            Scribe_Values.Look(ref nextPartnerSeekTick, "rdfQueenBroodNextPartnerSeekTick", 0);
            Scribe_Values.Look(ref lastRJWInteractionTick, "rdfQueenBroodLastRJWInteractionTick", -1);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn queen = Pawn;
            if (queen == null || !queen.Spawned || queen.Map == null || queen.Dead)
                return;

            anatomyStatus = RDFRJWAnatomyUtility.EnsureDollQueenFutaAnatomy(queen);
            TryLinkAvailableDolls();
            RDFDollQueenDefenseUtility.RefreshDefenseFromNearbyThreats(queen);

            int linkedCount = LinkedDollCount();
            AdvanceBroodProduction(linkedCount);
            TryAutoSeekRJWPartner(LinkedDollCount());
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);

            Pawn queen = Pawn;
            Pawn attacker = dinfo.Instigator as Pawn;
            if (queen == null || queen.Dead || attacker == null || attacker == queen || attacker.Dead)
                return;

            // Player/AI animal slaughter is an intentional management action and must
            // not be interpreted as an attack on the Queen's brood.
            if (attacker.CurJobDef == JobDefOf.Slaughter)
                return;

            // Ignore accidental/friendly fire. Only an attacker that is actually
            // hostile to the Queen may wake the brood's retaliation system.
            if (!attacker.HostileTo(queen))
                return;

            RDFDollQueenDefenseUtility.AlertQueenGroup(queen, attacker);
        }

        public void NotifyCompletedRJWInteraction(Pawn partner)
        {
            Pawn queen = Pawn;
            if (queen == null || queen.Dead || partner == null || !RDFDollQueenBroodRJWUtility.IsEligibleAdultPartner(partner))
                return;

            int now = Find.TickManager?.TicksGame ?? 0;
            lastRJWInteractionTick = now;
            acceleratedUntilTick = Math.Max(acceleratedUntilTick, now + RJWBoostDurationTicks);
            nextPartnerSeekTick = Math.Max(nextPartnerSeekTick, acceleratedUntilTick + Rand.RangeInclusive(2500, 6000));
        }

        private void AdvanceBroodProduction(int linkedCount)
        {
            Pawn queen = Pawn;
            if (queen == null || queen.Map == null || linkedCount >= RDFCreatureConstants.DollQueenPermanentDollCap)
                return;

            int now = Find.TickManager?.TicksGame ?? 0;
            float multiplier = now < acceleratedUntilTick ? RJWProductionMultiplier : 1f;
            broodProgress += (RareTickInterval / (float)BaseProductionTicks) * multiplier;
            if (broodProgress < 1f)
                return;

            Pawn doll = RDFDollReproductionUtility.SpawnLivingDoll(queen, null);
            if (doll == null)
            {
                broodProgress = 0.99f;
                return;
            }

            broodProgress = 0f;
            TryLinkAvailableDolls();
        }

        private void TryAutoSeekRJWPartner(int linkedCount)
        {
            Pawn queen = Pawn;
            if (queen == null || linkedCount >= RDFCreatureConstants.DollQueenPermanentDollCap || !RDFDollQueenBroodRJWUtility.RJWActive)
                return;

            int now = Find.TickManager?.TicksGame ?? 0;
            if (now < acceleratedUntilTick || now < nextPartnerSeekTick)
                return;

            float chance;
            int retryMin;
            int retryMax;
            if (linkedCount <= 2)
            {
                chance = 0.85f;
                retryMin = 2500;
                retryMax = 5500;
            }
            else if (linkedCount <= 5)
            {
                chance = 0.45f;
                retryMin = 5000;
                retryMax = 10000;
            }
            else
            {
                chance = 0.15f;
                retryMin = 10000;
                retryMax = 18000;
            }

            nextPartnerSeekTick = now + Rand.RangeInclusive(retryMin, retryMax);
            if (!Rand.Chance(chance))
                return;

            if (RDFDollQueenBroodRJWUtility.TryStartBroodInteraction(queen))
                nextPartnerSeekTick = now + 15000;
        }

        private int LinkedDollCount()
        {
            Pawn queen = Pawn;
            if (queen?.Map == null)
                return 0;

            return queen.Map.mapPawns.AllPawnsSpawned
                .Count(p => p?.def?.defName == "RDF_LivingDisplayDoll" &&
                            !p.Dead &&
                            p.TryGetComp<CompRDFQueenLinked>()?.Queen == queen);
        }

        private void TryLinkAvailableDolls()
        {
            Pawn queen = Pawn;
            if (queen == null || !queen.Spawned || queen.Map == null || queen.Dead)
                return;

            var linked = queen.Map.mapPawns.AllPawnsSpawned
                .Where(p => p?.def?.defName == "RDF_LivingDisplayDoll" && !p.Dead)
                .Select(p => new { Pawn = p, Link = p.TryGetComp<CompRDFQueenLinked>() })
                .Where(x => x.Link != null && x.Link.HasQueen && x.Link.Queen == queen)
                .ToList();

            // A tamed Queen owns her brood. This also converts dolls that were linked
            // while both Queen and dolls were still wild/factionless.
            if (queen.Faction == Faction.OfPlayer)
            {
                foreach (var item in linked)
                {
                    if (item.Pawn.Faction != Faction.OfPlayer)
                        item.Pawn.SetFaction(Faction.OfPlayer);
                }
            }

            int slots = RDFCreatureConstants.DollQueenPermanentDollCap - linked.Count;
            if (slots <= 0)
                return;

            // Living Display Dolls are Queen-born units. For reliability, an unlinked
            // doll on the same map may attach to the nearest available Queen regardless
            // of its temporary/dev-spawn faction state. This fixes wild/dev spawned pairs.
            var candidates = queen.Map.mapPawns.AllPawnsSpawned
                .Where(p => p?.def?.defName == "RDF_LivingDisplayDoll" && !p.Dead)
                .Select(p => new { Pawn = p, Link = p.TryGetComp<CompRDFQueenLinked>() })
                .Where(x => x.Link != null && !x.Link.HasQueen)
                .OrderBy(x => x.Pawn.Position.DistanceToSquared(queen.Position))
                .Take(slots)
                .ToList();

            foreach (var item in candidates)
            {
                // If another Queen is closer, let the doll-side comp claim that Queen
                // instead on its own spawn/rare tick. This Queen only claims currently
                // unlinked dolls and never steals an existing link.
                item.Link.SetQueen(queen);

                if (queen.Faction == Faction.OfPlayer && item.Pawn.Faction != Faction.OfPlayer)
                    item.Pawn.SetFaction(Faction.OfPlayer);
                else if (queen.Faction != null && item.Pawn.Faction == null)
                    item.Pawn.SetFaction(queen.Faction);
            }
        }

        private void Configure()
        {
            Pawn queen = Pawn;
            if (queen == null)
                return;

            queen.gender = Gender.Female;
            anatomyStatus = RDFRJWAnatomyUtility.EnsureDollQueenFutaAnatomy(queen);
        }

        public override string CompInspectStringExtra()
        {
            int count = LinkedDollCount();
            int now = Find.TickManager?.TicksGame ?? 0;
            bool boosted = now < acceleratedUntilTick;
            string production;
            if (count >= RDFCreatureConstants.DollQueenPermanentDollCap)
            {
                production = "Brood production: capped";
            }
            else
            {
                production = "Brood production: " + broodProgress.ToStringPercent() +
                             (boosted ? " (RJW accelerated x" + RJWProductionMultiplier.ToString("0") + ")" : " (slow)");
                if (boosted)
                {
                    float daysLeft = Math.Max(0, acceleratedUntilTick - now) / (float)GenDate.TicksPerDay;
                    production += "\nRJW boost remaining: " + daysLeft.ToString("0.0") + " days";
                }
            }

            return "Linked Display Dolls: " + count + "/" + RDFCreatureConstants.DollQueenPermanentDollCap +
                   "\n" + production +
                   "\nSex: Futanari (female)\n" + anatomyStatus;
        }
    }
}
