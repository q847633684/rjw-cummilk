using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public enum RDFDollOffspringOutcome
    {
        None = 0,
        Sentient = 1,
        Living = 2,
        Normal = 3
    }

    public sealed class GameComponent_RDFDollOffspringRegistry : GameComponent
    {
        private Dictionary<int, int> outcomeByMother = new Dictionary<int, int>();
        private List<int> saveMotherIds;
        private List<int> saveOutcomes;

        public GameComponent_RDFDollOffspringRegistry(Game game) { }

        public bool TryGet(Pawn mother, out RDFDollOffspringOutcome outcome)
        {
            outcome = RDFDollOffspringOutcome.None;
            if (mother == null) return false;
            int raw;
            if (!outcomeByMother.TryGetValue(mother.thingIDNumber, out raw)) return false;
            outcome = (RDFDollOffspringOutcome)raw;
            return true;
        }

        public void Set(Pawn mother, RDFDollOffspringOutcome outcome)
        {
            if (mother == null || outcome == RDFDollOffspringOutcome.None) return;
            outcomeByMother[mother.thingIDNumber] = (int)outcome;
        }

        public void Clear(Pawn mother)
        {
            if (mother != null) outcomeByMother.Remove(mother.thingIDNumber);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref outcomeByMother, "rdfDollOffspringOutcomes", LookMode.Value, LookMode.Value,
                ref saveMotherIds, ref saveOutcomes);
            if (outcomeByMother == null) outcomeByMother = new Dictionary<int, int>();
        }
    }

    internal static class RDFDollReproductionUtility
    {
        public const string SentientBodyGene = "RDF_Gene_Body_SentientDisplayDoll";
        public const string SentientXenotype = "RDF_SentientRubberdoll";
        public const string QueenRace = "RDF_DollQueen";
        public const string LivingDollRace = "RDF_LivingDisplayDoll";
        public const string LivingDollKind = "RDF_LivingDisplayDoll";

        public static GameComponent_RDFDollOffspringRegistry Registry
            => Current.Game?.GetComponent<GameComponent_RDFDollOffspringRegistry>();

        public static bool IsQueen(Pawn p) => p?.def?.defName == QueenRace;

        public static bool IsSentientDisplayDoll(Pawn p)
        {
            if (p?.genes == null) return false;
            return p.genes.GenesListForReading.Any(g => g?.def?.defName == SentientBodyGene && g.Active)
                || p.genes.Xenotype?.defName == SentientXenotype;
        }

        public static bool IsNormalHumanlike(Pawn p)
        {
            return p != null && p.RaceProps != null && p.RaceProps.Humanlike && !IsSentientDisplayDoll(p);
        }

        public static RDFDollOffspringOutcome RollFor(Pawn a, Pawn b)
        {
            if (a == null || b == null) return RDFDollOffspringOutcome.None;
            bool aS = IsSentientDisplayDoll(a), bS = IsSentientDisplayDoll(b);
            bool aQ = IsQueen(a), bQ = IsQueen(b);

            if (aS && bS)
            {
                float r = Rand.Value;
                if (r < 0.75f) return RDFDollOffspringOutcome.Sentient;
                if (r < 0.99f) return RDFDollOffspringOutcome.Living;
                return RDFDollOffspringOutcome.Normal;
            }

            if ((aS && IsNormalHumanlike(b)) || (bS && IsNormalHumanlike(a)))
                return Rand.Value < 0.5f ? RDFDollOffspringOutcome.Sentient : RDFDollOffspringOutcome.Normal;

            if ((aQ && IsNormalHumanlike(b)) || (bQ && IsNormalHumanlike(a)))
                return Rand.Value < 0.5f ? RDFDollOffspringOutcome.Sentient : RDFDollOffspringOutcome.Living;

            return RDFDollOffspringOutcome.None;
        }

        public static RDFDollOffspringOutcome GetOrRoll(Pawn mother, Pawn otherParent)
        {
            RDFDollOffspringOutcome outcome;
            var reg = Registry;
            if (reg != null && reg.TryGet(mother, out outcome)) return outcome;
            outcome = RollFor(mother, otherParent);
            if (outcome != RDFDollOffspringOutcome.None) reg?.Set(mother, outcome);
            return outcome;
        }

        public static void StripRDFGenesFromGeneSet(object geneSet)
        {
            if (geneSet == null) return;
            Type t = geneSet.GetType();
            foreach (FieldInfo fi in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!typeof(IList).IsAssignableFrom(fi.FieldType)) continue;
                IList list = fi.GetValue(geneSet) as IList;
                if (list == null || list.Count == 0) continue;
                bool containsGeneDef = list.Cast<object>().Any(x => x is GeneDef);
                if (!containsGeneDef) continue;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    GeneDef gd = list[i] as GeneDef;
                    if (gd != null && gd.defName != null && gd.defName.StartsWith("RDF_", StringComparison.Ordinal))
                        list.RemoveAt(i);
                }
            }
        }

        public static void ApplySentientXenotype(Pawn baby)
        {
            if (baby?.genes == null) return;
            XenotypeDef xeno = DefDatabase<XenotypeDef>.GetNamedSilentFail(SentientXenotype);
            if (xeno != null)
            {
                MethodInfo setXeno = baby.genes.GetType().GetMethod("SetXenotype", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(XenotypeDef) }, null);
                if (setXeno != null)
                {
                    setXeno.Invoke(baby.genes, new object[] { xeno });
                    baby.Drawer?.renderer?.SetAllGraphicsDirty();
                    return;
                }

                FieldInfo genesField = AccessTools.Field(typeof(XenotypeDef), "genes");
                IEnumerable<GeneDef> genes = genesField?.GetValue(xeno) as IEnumerable<GeneDef>;
                if (genes != null)
                    foreach (GeneDef gene in genes)
                        if (gene != null && !baby.genes.GenesListForReading.Any(g => g.def == gene))
                            baby.genes.AddGene(gene, true);
            }

            GeneDef body = DefDatabase<GeneDef>.GetNamedSilentFail(SentientBodyGene);
            if (body != null && !baby.genes.GenesListForReading.Any(g => g.def == body))
                baby.genes.AddGene(body, true);
            baby.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public static Pawn SpawnLivingDoll(Pawn mother, Pawn otherParent)
        {
            if (mother?.Map == null) return null;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(LivingDollKind);
            if (kind == null) return null;

            Faction faction = mother.Faction;
            Pawn doll = PawnGenerator.GeneratePawn(kind, faction);
            IntVec3 cell = mother.Position;
            if (!cell.Standable(mother.Map))
                cell = CellFinder.RandomClosewalkCellNear(mother.Position, mother.Map, 2);
            GenSpawn.Spawn(doll, cell, mother.Map, WipeMode.Vanish);

            Pawn queen = IsQueen(mother) ? mother : (IsQueen(otherParent) ? otherParent : null);
            if (queen != null)
            {
                CompRDFQueenLinked link = doll.TryGetComp<CompRDFQueenLinked>();
                link?.SetQueen(queen);
            }
            return doll;
        }
    }

    [StaticConstructorOnStartup]
    internal static class RDFDollReproductionHarmony
    {
        static RDFDollReproductionHarmony()
        {
            try
            {
                var h = new Harmony("rdf.creatures.displaydoll.reproduction");
                MethodInfo inherited = AccessTools.Method(typeof(PregnancyUtility), "GetInheritedGeneSet", new[] { typeof(Pawn), typeof(Pawn) });
                if (inherited != null)
                    h.Patch(inherited, postfix: new HarmonyMethod(typeof(RDFDollReproductionHarmony), nameof(InheritedGeneSetPostfix)) { priority = Priority.Last });

                MethodInfo setParents = FindDeclaredSetParentsMethod();
                if (setParents != null)
                    h.Patch(setParents, postfix: new HarmonyMethod(typeof(RDFDollReproductionHarmony), nameof(SetParentsPostfix)));
                else
                    Log.Warning("[RDF Creatures] Display Doll reproduction bridge: HediffWithParents.SetParents target not found; conception-time registry hook skipped.");

                foreach (MethodBase m in FindBirthMethods())
                    h.Patch(m,
                        prefix: new HarmonyMethod(typeof(RDFDollReproductionHarmony), nameof(BirthPrefix)) { priority = Priority.First },
                        postfix: new HarmonyMethod(typeof(RDFDollReproductionHarmony), nameof(BirthPostfix)) { priority = Priority.Last });

                Log.Message("[RDF Creatures] Display Doll reproduction bridge installed.");
            }
            catch (Exception e)
            {
                Log.Error("[RDF Creatures] Failed to install Display Doll reproduction bridge: " + e);
            }
        }

        private static MethodInfo FindDeclaredSetParentsMethod()
        {
            // RimWorld 1.6 declares the virtual implementation on HediffWithParents.
            // Scanning every pregnancy-derived type with GetMethods() also returns inherited
            // MethodInfo objects; Harmony rejects attempts to patch those as though they were
            // implemented on the derived type. Patch the single declared base method instead.
            return AccessTools.Method(
                typeof(HediffWithParents),
                "SetParents",
                new[] { typeof(Pawn), typeof(Pawn), typeof(GeneSet) });
        }

        private static IEnumerable<MethodBase> FindBirthMethods()
        {
            return typeof(Pawn).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                .Where(m => (m.Name == "DoBirthSpawn" || m.Name == "ApplyBirthOutcome") &&
                            m.GetParameters().Count(p => p.ParameterType == typeof(Pawn)) >= 1);
        }

        public static void InheritedGeneSetPostfix(Pawn father, Pawn mother, object __result)
        {
            if (father == null || mother == null || __result == null) return;
            RDFDollOffspringOutcome o = RDFDollReproductionUtility.GetOrRoll(mother, father);
            if (o == RDFDollOffspringOutcome.Normal || o == RDFDollOffspringOutcome.Living)
                RDFDollReproductionUtility.StripRDFGenesFromGeneSet(__result);
        }

        public static void SetParentsPostfix(object __instance, object[] __args)
        {
            try
            {
                Pawn mother = null;
                if (__instance is Hediff h) mother = h.pawn;
                if (mother == null) return;
                Pawn other = (__args ?? Array.Empty<object>()).OfType<Pawn>().FirstOrDefault(p => p != mother);
                if (other != null) RDFDollReproductionUtility.GetOrRoll(mother, other);
            }
            catch { }
        }

        public sealed class BirthState
        {
            public Pawn Mother;
            public Pawn Other;
            public RDFDollOffspringOutcome Outcome;
            public HashSet<int> PawnIds;
            public bool Replaced;
        }

        public static bool BirthPrefix(MethodBase __originalMethod, object __instance, object[] __args, ref BirthState __state)
        {
            try
            {
                Pawn mother = null;
                Pawn other = null;
                var pawns = (__args ?? Array.Empty<object>()).OfType<Pawn>().ToList();
                if (__instance is Hediff h && h.pawn != null) mother = h.pawn;
                if (mother == null) mother = pawns.FirstOrDefault(p => p?.Map != null);
                if (mother == null) return true;
                other = pawns.FirstOrDefault(p => p != mother);

                RDFDollOffspringOutcome outcome = RDFDollReproductionUtility.GetOrRoll(mother, other);
                if (outcome == RDFDollOffspringOutcome.None) return true;

                __state = new BirthState
                {
                    Mother = mother,
                    Other = other,
                    Outcome = outcome,
                    PawnIds = mother.Map?.mapPawns?.AllPawnsSpawned != null
                        ? new HashSet<int>(mother.Map.mapPawns.AllPawnsSpawned.Select(p => p.thingIDNumber))
                        : new HashSet<int>()
                };

                if (outcome == RDFDollOffspringOutcome.Living && __originalMethod != null && __originalMethod.Name == "DoBirthSpawn")
                {
                    RDFDollReproductionUtility.SpawnLivingDoll(mother, other);
                    RDFDollReproductionUtility.Registry?.Clear(mother);
                    __state.Replaced = true;
                    return false;
                }
            }
            catch (Exception e)
            {
                Log.Warning("[RDF Creatures] Birth bridge prefix failed: " + e.Message);
            }
            return true;
        }

        public static void BirthPostfix(BirthState __state)
        {
            if (__state == null || __state.Replaced || __state.Mother?.Map == null) return;
            try
            {
                if (__state.Outcome == RDFDollOffspringOutcome.Sentient)
                {
                    var newborns = __state.Mother.Map.mapPawns.AllPawnsSpawned
                        .Where(p => p != null && !__state.PawnIds.Contains(p.thingIDNumber) && p.RaceProps.Humanlike)
                        .Where(p => p.Position.DistanceToSquared(__state.Mother.Position) <= 16)
                        .ToList();
                    foreach (Pawn baby in newborns)
                        RDFDollReproductionUtility.ApplySentientXenotype(baby);
                }
                RDFDollReproductionUtility.Registry?.Clear(__state.Mother);
            }
            catch (Exception e)
            {
                Log.Warning("[RDF Creatures] Birth bridge postfix failed: " + e.Message);
            }
        }
    }
}
