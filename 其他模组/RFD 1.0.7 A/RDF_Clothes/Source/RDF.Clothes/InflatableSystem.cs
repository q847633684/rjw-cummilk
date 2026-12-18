using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.Clothes
{
    public enum RDFInflatableDevice { Anal, Vaginal, Urethral, Gag, Nipple }
    public enum RDFInflatableMode { Standard, Automatic }
    public enum RDFInflatableSize { Deflated = 0, S = 1, M = 2, L = 3, XL = 4, XXL = 5 }

    public class CompProperties_RDFInflatable : CompProperties
    {
        public RDFInflatableDevice device = RDFInflatableDevice.Anal;
        public int automaticTicks = 2500;
        public CompProperties_RDFInflatable() { compClass = typeof(CompRDFInflatable); }
    }

    public class CompRDFInflatable : ThingComp
    {
        public RDFInflatableMode mode = RDFInflatableMode.Standard;
        public RDFInflatableSize size = RDFInflatableSize.Deflated;
        public bool locked = false;
        public int automaticDirection = 1;
        public int lastAutomaticTick = -1;

        public CompProperties_RDFInflatable Props { get { return (CompProperties_RDFInflatable)props; } }
        public Apparel Apparel { get { return parent as Apparel; } }
        public Pawn Wearer { get { Apparel a = Apparel; return a == null ? null : a.Wearer; } }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref mode, "rdfInflatableMode", RDFInflatableMode.Standard);
            Scribe_Values.Look(ref size, "rdfInflatableSize", RDFInflatableSize.Deflated);
            Scribe_Values.Look(ref locked, "rdfInflatableLocked", false);
            Scribe_Values.Look(ref automaticDirection, "rdfInflatableDirection", 1);
            Scribe_Values.Look(ref lastAutomaticTick, "rdfInflatableLastAuto", -1);
        }
    }

    internal static class RDFInflatableUtility
    {
        internal static bool ExternalRemovalBypass = false;
        private static List<MethodInfo> quirkStringMethods;
        private static readonly int[] BaseComfort = new int[] { 1, 2, 3, 4, 5 };
        private static readonly int[] HardCap = new int[] { 4, 5, 5, 5, 5 };
        private static readonly int[,] BaseMood = new int[,] {
            { 2, 0, -4, -8, -12, -18 },
            { 0, 0, 1, 0, -3, -7 },
            { -5, -2, 2, 5, 8, 10 },
            { -8, -3, 4, 8, 13, 18 }
        };
        internal static readonly string[] SizeNames = new string[] { "Deflated", "S", "M", "L", "XL", "XXL" };

        internal static CompRDFInflatable Comp(Apparel apparel)
        {
            return apparel == null ? null : apparel.GetComp<CompRDFInflatable>();
        }

        internal static bool IsInflatable(Apparel apparel)
        {
            return Comp(apparel) != null;
        }

        internal static CompRDFInflatable WornComp(Pawn pawn, RDFInflatableDevice device)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return null;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                CompRDFInflatable c = Comp(worn[i]);
                if (c != null && c.Props.device == device) return c;
            }
            return null;
        }

        internal static string DeviceLabel(RDFInflatableDevice d)
        {
            switch (d)
            {
                case RDFInflatableDevice.Anal: return "Anal Inflatable Plug";
                case RDFInflatableDevice.Vaginal: return "Vaginal Inflatable Plug";
                case RDFInflatableDevice.Urethral: return "Penis Inflatable Plug";
                case RDFInflatableDevice.Gag: return "Inflatable Penis Gag";
                case RDFInflatableDevice.Nipple: return "Inflatable Nipple Plugs";
            }
            return "inflatable";
        }

        internal static string StateDefName(RDFInflatableDevice d, RDFInflatableSize s)
        {
            return "RDF_InflatableState_" + d.ToString() + "_" + s.ToString();
        }

        internal static string AdaptDefName(RDFInflatableDevice d)
        {
            return "RDF_InflatableAdaptation_" + d.ToString();
        }

        private static bool HasText(string text, string token)
        {
            return !string.IsNullOrEmpty(text) && text.ToLowerInvariant().Contains(token.ToLowerInvariant());
        }

        private static int TextScore(string text, RDFInflatableDevice d)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            string s = text.ToLowerInvariant();
            int score = 0;
            if (s.Contains("masoch")) score += 4;
            if (s.Contains("inflatable") || s.Contains("inflation fetish")) score += 3;
            if (s.Contains("bondage") || s.Contains("submiss")) score += 1;
            if (d == RDFInflatableDevice.Anal && (s.Contains("anal") || s.Contains("plug"))) score += 2;
            if (d == RDFInflatableDevice.Vaginal && (s.Contains("vaginal") || s.Contains("vagina"))) score += 2;
            if (d == RDFInflatableDevice.Urethral && (s.Contains("ureth") || s.Contains("penis") || s.Contains("sound"))) score += 2;
            if (d == RDFInflatableDevice.Gag && (s.Contains("gag") || s.Contains("chok") || s.Contains("breathplay"))) score += 2;
            if (d == RDFInflatableDevice.Nipple && (s.Contains("nipple") || s.Contains("breast"))) score += 2;
            if (s.Contains("wimp") || s.Contains("inflatable hater") || s.Contains("gag hater")) score -= 4;
            return score;
        }

        private static void EnsureQuirkMethods()
        {
            if (quirkStringMethods != null) return;
            quirkStringMethods = new List<MethodInfo>();
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < assemblies.Length; a++)
            {
                Type[] types;
                try { types = assemblies[a].GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                if (types == null) continue;
                for (int t = 0; t < types.Length; t++)
                {
                    Type type = types[t];
                    if (type == null || type.FullName == null || type.FullName.ToLowerInvariant().IndexOf("quirk") < 0) continue;
                    MethodInfo[] methods;
                    try { methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
                    catch { continue; }
                    for (int m = 0; m < methods.Length; m++)
                    {
                        MethodInfo method = methods[m];
                        if (method.ReturnType != typeof(bool)) continue;
                        ParameterInfo[] ps = method.GetParameters();
                        if (ps.Length != 2) continue;
                        bool pawnString =
                            (typeof(Pawn).IsAssignableFrom(ps[0].ParameterType) && ps[1].ParameterType == typeof(string)) ||
                            (ps[0].ParameterType == typeof(string) && typeof(Pawn).IsAssignableFrom(ps[1].ParameterType));
                        if (pawnString) quirkStringMethods.Add(method);
                    }
                }
            }
        }

        private static bool HasOptionalQuirk(Pawn pawn, string token)
        {
            EnsureQuirkMethods();
            for (int i = 0; i < quirkStringMethods.Count; i++)
            {
                MethodInfo method = quirkStringMethods[i];
                ParameterInfo[] ps = method.GetParameters();
                object[] args = new object[2];
                if (typeof(Pawn).IsAssignableFrom(ps[0].ParameterType)) { args[0] = pawn; args[1] = token; }
                else { args[0] = token; args[1] = pawn; }
                try { object r = method.Invoke(null, args); if (r is bool && (bool)r) return true; }
                catch { }
            }
            return false;
        }

        internal static int PreferenceBand(Pawn pawn, RDFInflatableDevice d)
        {
            int score = 0;
            if (pawn != null && pawn.story != null && pawn.story.traits != null && pawn.story.traits.allTraits != null)
            {
                List<Trait> traits = pawn.story.traits.allTraits;
                for (int i = 0; i < traits.Count; i++)
                    if (traits[i] != null && traits[i].def != null) score += TextScore(traits[i].def.defName + " " + traits[i].def.label, d);
            }
            if (pawn != null && pawn.health != null && pawn.health.hediffSet != null)
            {
                List<Hediff> hs = pawn.health.hediffSet.hediffs;
                for (int i = 0; i < hs.Count; i++)
                    if (hs[i] != null && hs[i].def != null && !hs[i].def.defName.StartsWith("RDF_Inflatable")) score += TextScore(hs[i].def.defName + " " + hs[i].def.label, d);
            }
            if (ModsConfig.BiotechActive && pawn != null && pawn.genes != null)
            {
                List<Gene> genes = pawn.genes.GenesListForReading;
                if (genes != null) for (int i = 0; i < genes.Count; i++) if (genes[i] != null && genes[i].def != null) score += TextScore(genes[i].def.defName + " " + genes[i].def.label, d);
            }
            string[] generic = new string[] { "Masochist", "Masochism", "Inflatable", "Inflation", "Bondage", "Submissive" };
            for (int i = 0; i < generic.Length; i++) if (HasOptionalQuirk(pawn, generic[i])) score += 2;
            if (d == RDFInflatableDevice.Anal && (HasOptionalQuirk(pawn, "Anal") || HasOptionalQuirk(pawn, "Plug"))) score += 2;
            if (d == RDFInflatableDevice.Gag && (HasOptionalQuirk(pawn, "Gag") || HasOptionalQuirk(pawn, "Choking"))) score += 2;
            if (score < 0) return 0;
            if (score == 0) return 1;
            if (score < 4) return 2;
            return 3;
        }

        internal static BodyPartRecord BodyPart(Pawn pawn, RDFInflatableDevice d)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return null;
            string token = d == RDFInflatableDevice.Anal ? "anus" : d == RDFInflatableDevice.Vaginal ? "vagina" : d == RDFInflatableDevice.Urethral ? "penis" : d == RDFInflatableDevice.Nipple ? "breast" : "jaw";
            List<Hediff> hs = pawn.health.hediffSet.hediffs;

            // Nipple plugs must appear on exactly the same Health-tab body-part path
            // as the pawn's RJW Breast anatomy (for example "Breasts (Massive)").
            // We therefore resolve that anatomy Hediff first and reuse its Part.
            if (d == RDFInflatableDevice.Nipple)
            {
                for (int i = 0; i < hs.Count; i++)
                {
                    Hediff breast = hs[i];
                    if (breast == null || breast.def == null || breast.Part == null || breast.def.defName.StartsWith("RDF_Inflatable")) continue;
                    if (HasText(breast.def.defName, "breast") || HasText(breast.def.label, "breast")) return breast.Part;
                }
            }

            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h == null || h.def == null || h.Part == null || h.def.defName.StartsWith("RDF_Inflatable")) continue;
                if (HasText(h.def.defName, token) || HasText(h.def.label, token)) return h.Part;
            }
            if (pawn.RaceProps != null && pawn.RaceProps.body != null && pawn.RaceProps.body.AllParts != null)
            {
                List<BodyPartRecord> parts = pawn.RaceProps.body.AllParts;
                string[] fallbacks;
                if (d == RDFInflatableDevice.Gag) fallbacks = new string[] { "jaw", "mouth", "teeth", "beak" };
                else if (d == RDFInflatableDevice.Nipple) fallbacks = new string[] { "chest", "torso" };
                else if (d == RDFInflatableDevice.Anal) fallbacks = new string[] { "anus", "genitals" };
                else fallbacks = new string[] { "genitals" };
                for (int f = 0; f < fallbacks.Length; f++)
                    for (int i = 0; i < parts.Count; i++)
                        if (parts[i] != null && parts[i].def != null && (HasText(parts[i].def.defName, fallbacks[f]) || HasText(parts[i].def.label, fallbacks[f]))) return parts[i];
            }
            return null;
        }

        internal static float AnatomySeverity(Pawn pawn, RDFInflatableDevice d)
        {
            if (d == RDFInflatableDevice.Gag) return 0.50f;
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return 0.50f;
            string token = d == RDFInflatableDevice.Anal ? "anus" : d == RDFInflatableDevice.Vaginal ? "vagina" : d == RDFInflatableDevice.Urethral ? "penis" : "breast";
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h == null || h.def == null || h.def.defName.StartsWith("RDF_Inflatable")) continue;
                if (HasText(h.def.defName, token) || HasText(h.def.label, token)) return h.Severity;
            }
            return 0.50f;
        }

        internal static int AnatomyTier(Pawn pawn, RDFInflatableDevice d)
        {
            float s = AnatomySeverity(pawn, d);
            if (s < 0.15f) return 0;
            if (s < 0.30f) return 1;
            if (s < 0.55f) return 2;
            if (s < 0.80f) return 3;
            return 4;
        }

        internal static string AnatomyTierName(int tier)
        {
            if (tier <= 0) return "Micro";
            if (tier == 1) return "Small";
            if (tier == 2) return "Average";
            if (tier == 3) return "Large";
            return "Huge/Massive";
        }

        internal static Hediff Adaptation(Pawn pawn, RDFInflatableDevice d, bool create)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return null;
            string dn = AdaptDefName(d);
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++) if (hs[i] != null && hs[i].def != null && hs[i].def.defName == dn) return hs[i];
            if (!create) return null;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(dn);
            if (def == null) return null;
            BodyPartRecord part = BodyPart(pawn, d);
            Hediff hnew = HediffMaker.MakeHediff(def, pawn, part);
            hnew.Severity = 0.01f;
            pawn.health.AddHediff(hnew, part);
            return hnew;
        }

        internal static int AdaptationStage(Pawn pawn, RDFInflatableDevice d)
        {
            Hediff h = Adaptation(pawn, d, false);
            float s = h == null ? 0f : h.Severity;
            if (s < 0.25f) return 0;
            if (s < 0.50f) return 1;
            if (s < 0.75f) return 2;
            return 3;
        }

        internal static string AdaptationName(int stage)
        {
            if (stage <= 0) return "Unaccustomed";
            if (stage == 1) return "Familiar";
            if (stage == 2) return "Adapted";
            return "Conditioned";
        }

        internal static int HardCapFor(Pawn pawn, RDFInflatableDevice d)
        {
            return HardCap[Mathf.Clamp(AnatomyTier(pawn, d), 0, 4)];
        }

        internal static int ComfortCap(Pawn pawn, RDFInflatableDevice d)
        {
            int tier = Mathf.Clamp(AnatomyTier(pawn, d), 0, 4);
            return Mathf.Min(HardCap[tier], BaseComfort[tier] + AdaptationStage(pawn, d));
        }

        internal static int PreferredSize(Pawn pawn, RDFInflatableDevice d)
        {
            int band = PreferenceBand(pawn, d);
            int comfort = ComfortCap(pawn, d);
            int hard = HardCapFor(pawn, d);
            if (band == 0) return Mathf.Min(1, hard);
            if (band == 1) return Mathf.Min(2, hard);
            if (band == 2) return Mathf.Min(comfort, hard);
            return hard;
        }

        internal static int MoodValue(Pawn pawn, CompRDFInflatable c)
        {
            int band = PreferenceBand(pawn, c.Props.device);
            int size = (int)c.size;
            int mood = BaseMood[band, size];
            int comfort = ComfortCap(pawn, c.Props.device);
            int hard = HardCapFor(pawn, c.Props.device);
            if (size > comfort)
            {
                int over = size - comfort;
                if (band == 3) mood += size > hard ? 4 : 2 * over;
                else if (size > hard) mood -= 15;
                else if (over == 1) mood -= 4;
                else mood -= 9;
            }
            if (c.locked)
            {
                if (band == 0) mood -= 6;
                else if (band == 1) mood -= 2;
                else if (band == 2) mood += 3;
                else mood += 6;
            }
            return Mathf.Clamp(mood, -22, 22);
        }

        internal static int MoodStage(int mood)
        {
            int[] values = new int[] { -22, -18, -14, -10, -6, -3, 0, 3, 6, 10, 14, 18, 22 };
            int best = 0; int dist = 999;
            for (int i = 0; i < values.Length; i++) { int d = Math.Abs(values[i] - mood); if (d < dist) { dist = d; best = i; } }
            return best;
        }

        internal static void SyncState(Pawn pawn, CompRDFInflatable c)
        {
            if (pawn == null || c == null || pawn.health == null || pawn.health.hediffSet == null) return;
            string prefix = "RDF_InflatableState_" + c.Props.device.ToString() + "_";
            string want = StateDefName(c.Props.device, c.size);
            Hediff existing = null;
            List<Hediff> remove = new List<Hediff>();
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h != null && h.def != null && h.def.defName.StartsWith(prefix))
                {
                    if (h.def.defName == want) existing = h; else remove.Add(h);
                }
            }
            for (int i = 0; i < remove.Count; i++) pawn.health.RemoveHediff(remove[i]);
            if (existing == null)
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(want);
                if (def != null)
                {
                    BodyPartRecord part = BodyPart(pawn, c.Props.device);
                    Hediff h = HediffMaker.MakeHediff(def, pawn, part);
                    pawn.health.AddHediff(h, part);
                }
            }
            SyncOverstretch(pawn, c);
        }

        internal static void SyncOverstretch(Pawn pawn, CompRDFInflatable c)
        {
            BodyPartRecord part = BodyPart(pawn, c.Props.device);
            Hediff found = null;
            string overDefName = "RDF_InflatableOverstretch_" + c.Props.device.ToString();
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++) if (hs[i] != null && hs[i].def != null && hs[i].def.defName == overDefName && hs[i].Part == part) { found = hs[i]; break; }
            int size = (int)c.size;
            int comfort = ComfortCap(pawn, c.Props.device);
            int hard = HardCapFor(pawn, c.Props.device);
            if (size <= comfort)
            {
                if (found != null) pawn.health.RemoveHediff(found);
                return;
            }
            if (found == null)
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(overDefName);
                if (def == null) return;
                found = HediffMaker.MakeHediff(def, pawn, part);
                pawn.health.AddHediff(found, part);
            }
            if (size > hard) found.Severity = 1f;
            else if (size - comfort >= 2) found.Severity = 0.67f;
            else found.Severity = 0.34f;
        }

        internal static void CleanupState(Pawn pawn, RDFInflatableDevice d)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return;
            string prefix = "RDF_InflatableState_" + d.ToString() + "_";
            string overDefName = "RDF_InflatableOverstretch_" + d.ToString();
            BodyPartRecord part = BodyPart(pawn, d);
            List<Hediff> remove = new List<Hediff>();
            List<Hediff> hs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                Hediff h = hs[i];
                if (h == null || h.def == null) continue;
                if (h.def.defName.StartsWith(prefix)) remove.Add(h);
                if (h.def.defName == overDefName && h.Part == part) remove.Add(h);
            }
            for (int i = 0; i < remove.Count; i++) if (pawn.health.hediffSet.hediffs.Contains(remove[i])) pawn.health.RemoveHediff(remove[i]);
        }

        internal static void AddAdaptation(Pawn pawn, CompRDFInflatable c)
        {
            if ((int)c.size <= 0) return;
            Hediff h = Adaptation(pawn, c.Props.device, true);
            if (h == null) return;
            float inc = 0.00015f * (float)((int)c.size);
            h.Severity = Mathf.Min(1f, h.Severity + inc);
        }

        internal static string DetailedDescription(Pawn pawn, CompRDFInflatable c)
        {
            int tier = AnatomyTier(pawn, c.Props.device);
            int adapt = AdaptationStage(pawn, c.Props.device);
            int comfort = ComfortCap(pawn, c.Props.device);
            int hard = HardCapFor(pawn, c.Props.device);

            string physical;
            if ((int)c.size > hard)
                physical = " It is beyond what this anatomy can ever become comfortable with; the stretching remains genuinely painful no matter how accustomed I get.";
            else if ((int)c.size > comfort)
                physical = " It is larger than I am currently used to, so the pressure and stretching still hurt.";
            else
                physical = " My body is currently accustomed to this amount of pressure and stretching.";

            string specific = "";
            if (c.Props.device == RDFInflatableDevice.Anal)
            {
                if (c.size == RDFInflatableSize.Deflated) specific = " The deflated plug is still seated in my ass, but it gives me very little fullness.";
                else if (c.size == RDFInflatableSize.S || c.size == RDFInflatableSize.M) specific = " The plug is swollen inside my ass and I can feel it pressing outward whenever I move.";
                else specific = " The inflated plug fills and stretches my ass firmly, keeping me constantly aware of how much is inside me.";
            }
            else if (c.Props.device == RDFInflatableDevice.Vaginal)
            {
                if (c.size == RDFInflatableSize.Deflated) specific = " The deflated plug is still inside my vagina, but it barely fills me.";
                else if (c.size == RDFInflatableSize.S || c.size == RDFInflatableSize.M) specific = " The plug is expanding inside my vagina and its pressure shifts against me whenever I move.";
                else specific = " The swollen plug fills and stretches my vagina deeply, leaving persistent internal pressure that I cannot ignore.";
            }
            else if (c.Props.device == RDFInflatableDevice.Urethral)
            {
                if (c.size == RDFInflatableSize.Deflated) specific = " The deflated plug is still seated inside my penis and urethra, but the internal pressure is slight.";
                else if (c.size == RDFInflatableSize.S || c.size == RDFInflatableSize.M) specific = " The plug is swelling inside my penis and pressing outward along my urethra.";
                else specific = " The inflated plug occupies and stretches my urethra from the inside, producing deep pressure through my penis that I feel with every movement.";
            }
            else if (c.Props.device == RDFInflatableDevice.Gag)
            {
                if (c.size == RDFInflatableSize.Deflated) specific = " The deflated penis gag is still in my mouth, but it leaves enough room to eat and speak almost normally.";
                else if (c.size == RDFInflatableSize.S || c.size == RDFInflatableSize.M) specific = " The penis gag fills more of my mouth and presses toward my throat; every swallow makes me feel it again and my speech is increasingly muffled.";
                else specific = " The swollen penis gag packs my mouth full and presses deep toward my throat; swallowing forces me to feel its depth and speaking around it becomes nearly or completely impossible.";
            }
            else if (c.Props.device == RDFInflatableDevice.Nipple)
            {
                if (c.size == RDFInflatableSize.Deflated) specific = " The paired plugs are still seated in my nipples, but they apply very little pressure.";
                else if (c.size == RDFInflatableSize.S || c.size == RDFInflatableSize.M) specific = " Both plugs are swelling in my nipples and keeping my breasts increasingly sensitive.";
                else specific = " The swollen nipple plugs stretch both nipples firmly from within, leaving persistent paired pressure and sensitivity across my breasts.";
            }

            string lockedText = c.locked
                ? " The device is locked in place. I cannot pull it out myself; another pawn has to remove it."
                : "";

            string deviceName = DeviceLabel(c.Props.device);
            return specific + physical + lockedText +
                "\n" + deviceName + " status — inflation: " + SizeNames[(int)c.size] +
                "; anatomy fit: " + AnatomyTierName(tier) +
                "; device adaptation: " + AdaptationName(adapt) +
                "; comfortable maximum: " + SizeNames[comfort] +
                "; anatomical maximum: " + SizeNames[hard] + ".";
        }

        internal static Pawn NearestHelper(Pawn wearer)
        {
            if (wearer == null || wearer.Map == null) return null;
            Pawn best = null; int bestDist = int.MaxValue;
            foreach (Pawn p in wearer.Map.mapPawns.FreeColonistsSpawned)
            {
                if (p == null || p == wearer || p.Dead || p.Downed || p.jobs == null) continue;
                int dx = p.Position.x - wearer.Position.x; int dz = p.Position.z - wearer.Position.z;
                int dist = dx * dx + dz * dz;
                if (dist < bestDist) { bestDist = dist; best = p; }
            }
            return best;
        }
    }

    public class MapComponent_RDFInflatables : MapComponent
    {
        // Retained for save/runtime compatibility. TPS pass 2 dispatches this
        // original 250-tick logic through MapComponent_RDFBreathControl.
        public MapComponent_RDFInflatables(Map map) : base(map) { }

        public override void MapComponentTick() { }

        internal static void ProcessPawn(Pawn pawn, int tick)
        {
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) return;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                CompRDFInflatable c = RDFInflatableUtility.Comp(ap);
                if (c == null) continue;

                if (pawn.outfits != null && pawn.outfits.forcedHandler != null && pawn.outfits.forcedHandler.IsForced(ap))
                {
                    c.locked = true;
                    if (!pawn.apparel.IsLocked(ap)) pawn.apparel.Lock(ap);
                    pawn.outfits.forcedHandler.SetForced(ap, false);
                }

                if (c.locked && !pawn.apparel.IsLocked(ap)) pawn.apparel.Lock(ap);

                if (c.mode == RDFInflatableMode.Standard)
                {
                    // IMPORTANT: inflation size is persistent state on THIS SAME Apparel instance.
                    // Never replace, despawn, destroy or spawn a different item for a size change.
                    if (tick % 2500 == 0)
                        c.size = (RDFInflatableSize)RDFInflatableUtility.PreferredSize(pawn, c.Props.device);
                }
                else
                {
                    if (c.lastAutomaticTick < 0) c.lastAutomaticTick = tick;
                    if (tick - c.lastAutomaticTick >= c.Props.automaticTicks)
                    {
                        int hard = RDFInflatableUtility.HardCapFor(pawn, c.Props.device);
                        int next = (int)c.size + c.automaticDirection;
                        if (next >= hard) { next = hard; c.automaticDirection = -1; }
                        if (next <= 0) { next = 0; c.automaticDirection = 1; }
                        c.size = (RDFInflatableSize)next;
                        c.lastAutomaticTick = tick;
                    }
                }

                RDFInflatableUtility.AddAdaptation(pawn, c);
                RDFInflatableUtility.SyncState(pawn, c);
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    internal static class Patch_RDFInflatableGizmos
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result) { __result = Append(__result, __instance); }
        private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> original, Pawn pawn)
        {
            if (original != null) foreach (Gizmo g in original) yield return g;
            if (pawn == null || pawn.apparel == null || pawn.apparel.WornApparel == null) yield break;
            List<Apparel> worn = pawn.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i]; CompRDFInflatable c = RDFInflatableUtility.Comp(ap);
                if (c == null) continue;
                Command_Action mode = new Command_Action();
                mode.defaultLabel = RDFInflatableUtility.DeviceLabel(c.Props.device) + ": " + (c.mode == RDFInflatableMode.Standard ? "Standard" : "Automatic");
                mode.defaultDesc = RDFInflatableUtility.DeviceLabel(c.Props.device) + " status: " + RDFInflatableUtility.SizeNames[(int)c.size] + ". Standard selects a wearer-specific size from anatomy, preference and this device's adaptation. Automatic repeatedly inflates and deflates this specific device without exceeding the wearer's anatomical maximum.";
                mode.icon = ContentFinder<Texture2D>.Get(c.mode == RDFInflatableMode.Standard ? "UI/Commands/RDFBreathplay/ModeStandard" : "UI/Commands/RDFBreathplay/ModeAutomatic", true);
                CompRDFInflatable local = c;
                mode.action = delegate { local.mode = local.mode == RDFInflatableMode.Standard ? RDFInflatableMode.Automatic : RDFInflatableMode.Standard; local.lastAutomaticTick = Find.TickManager.TicksGame; };
                yield return mode;

                if (!c.locked)
                {
                    Command_Action lockCmd = new Command_Action();
                    lockCmd.defaultLabel = "Lock " + RDFInflatableUtility.DeviceLabel(c.Props.device);
                    lockCmd.defaultDesc = "Lock the " + RDFInflatableUtility.DeviceLabel(c.Props.device) + " onto this wearer. Once locked, the wearer cannot remove or unlock this device personally; another pawn must perform the removal.";
                    lockCmd.icon = ContentFinder<Texture2D>.Get("UI/Commands/RDFBreathplay/Lock", true);
                    CompRDFInflatable lc = c; Apparel lap = ap; Pawn lp = pawn;
                    lockCmd.action = delegate { lc.locked = true; if (lp.apparel != null && !lp.apparel.IsLocked(lap)) lp.apparel.Lock(lap); };
                    yield return lockCmd;
                }
                else
                {
                    Command_Action remove = new Command_Action();
                    remove.defaultLabel = "Have another pawn remove " + RDFInflatableUtility.DeviceLabel(c.Props.device);
                    remove.defaultDesc = "Order the nearest available colonist to remove the locked " + RDFInflatableUtility.DeviceLabel(c.Props.device) + " from this wearer. The wearer cannot perform this removal personally.";
                    remove.icon = ContentFinder<Texture2D>.Get("UI/Commands/RDFBreathplay/Unlock", true);
                    Apparel rap = ap; Pawn rp = pawn;
                    remove.action = delegate {
                        Pawn helper = RDFInflatableUtility.NearestHelper(rp);
                        if (helper == null) { Messages.Message("No other available colonist can remove the locked " + RDFInflatableUtility.DeviceLabel(c.Props.device) + ".", MessageTypeDefOf.RejectInput, false); return; }
                        JobDef def = DefDatabase<JobDef>.GetNamedSilentFail("RDF_RemoveLockedInflatable");
                        if (def == null) { Messages.Message("The locked " + RDFInflatableUtility.DeviceLabel(c.Props.device) + " cannot be removed because the RDF removal job definition is unavailable.", MessageTypeDefOf.RejectInput, false); return; }
                        Job job = JobMaker.MakeJob(def, rp, rap);
                        helper.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                    };
                    yield return remove;
                }

                if (Prefs.DevMode)
                {
                    Command_Action sizeCmd = new Command_Action();
                    sizeCmd.defaultLabel = "DEV " + RDFInflatableUtility.DeviceLabel(c.Props.device) + " size: " + RDFInflatableUtility.SizeNames[(int)c.size];
                    sizeCmd.defaultDesc = "Developer test control for the " + RDFInflatableUtility.DeviceLabel(c.Props.device) + ": advance this device by one inflation step, wrapping from XXL back to Deflated. Normal gameplay uses Standard or Automatic mode.";
                    sizeCmd.icon = ContentFinder<Texture2D>.Get("UI/Commands/RDFBreathplay/IntensityUp", true);
                    CompRDFInflatable sc = c; Pawn sp = pawn;
                    sizeCmd.action = delegate { int n = ((int)sc.size + 1) % 6; sc.size = (RDFInflatableSize)n; RDFInflatableUtility.SyncState(sp, sc); };
                    yield return sizeCmd;
                }
            }
        }
    }

    // RDF inflatables are specialist devices, not ordinary outfit upgrades.
    // Vanilla OptimizeApparel otherwise sees the empty custom layers as "free"
    // apparel and may autonomously take freshly crafted devices from storage.
    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), "ApparelScoreRaw")]
    internal static class Patch_RDFInflatable_OptimizeApparel
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(Pawn pawn, Apparel ap, ref float __result)
        {
            CompRDFInflatable c = RDFInflatableUtility.Comp(ap);
            if (c == null) return;

            if (ap != null && ap.Wearer == pawn)
            {
                // Once deliberately worn, vanilla outfit optimization should not
                // silently strip or replace the device.
                __result = Mathf.Max(__result, 1000f);
            }
            else
            {
                // Unworn devices stay in storage until a deliberate Wear/Force Wear order.
                __result = -1000f;
            }
        }
    }


    [HarmonyPatch(typeof(ApparelUtility), "CanWearTogether")]
    internal static class Patch_RDFInflatableSlotConflicts
    {
        static void Postfix(ThingDef __0, ThingDef __1, ref bool __result)
        {
            if (!__result || __0 == null || __1 == null) return;
            if (Conflicts(__0.defName, __1.defName) || Conflicts(__1.defName, __0.defName)) __result = false;
        }
        private static bool Conflicts(string rdf, string other)
        {
            if (string.IsNullOrEmpty(rdf) || string.IsNullOrEmpty(other)) return false;
            if (rdf == "RDF_InflatableVaginal" && (other == "Absorber_Tampon" || other == "Absorber_Tampon_Dirty")) return true;
            if (rdf == "RDF_InflatableAnal" && other.IndexOf("AnalPlug", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (rdf == "RDF_InflatableGag" && (other == "GagBall" || other == "GagRing")) return true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Remove")]
    internal static class Patch_RDFInflatableRemoveProtection
    {
        static bool Prefix(Apparel ap, ref Pawn __state)
        {
            __state = null;
            CompRDFInflatable c = RDFInflatableUtility.Comp(ap);
            if (c != null && c.locked && !RDFInflatableUtility.ExternalRemovalBypass && ap != null && !ap.Destroyed) return false;
            if (c != null && ap != null) __state = ap.Wearer;
            return true;
        }
        static void Postfix(Apparel ap, Pawn __state)
        {
            if (__state == null) return;
            CompRDFInflatable c = RDFInflatableUtility.Comp(ap);
            if (c != null) RDFInflatableUtility.CleanupState(__state, c.Props.device);
        }
    }

    public class JobDriver_RDFRemoveLockedInflatable : JobDriver
    {
        private Pawn Wearer { get { return job.GetTarget(TargetIndex.A).Thing as Pawn; } }
        private Apparel Device { get { return job.GetTarget(TargetIndex.B).Thing as Apparel; } }
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn target = Wearer;
            return target != null && pawn.Reserve(target, job, 1, -1, null, errorOnFailed);
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(180);
            Toil remove = new Toil();
            remove.initAction = delegate {
                Pawn target = Wearer; Apparel ap = Device;
                if (target == null || ap == null || target.apparel == null || ap.Wearer != target) return;
                CompRDFInflatable c = RDFInflatableUtility.Comp(ap);
                if (c == null || !c.locked) return;
                c.locked = false;
                RDFInflatableUtility.ExternalRemovalBypass = true;
                try
                {
                    if (target.apparel.IsLocked(ap)) target.apparel.Unlock(ap);
                    target.apparel.Remove(ap);
                    if (!ap.Spawned && target.Map != null) GenSpawn.Spawn(ap, target.Position, target.Map);
                }
                finally { RDFInflatableUtility.ExternalRemovalBypass = false; }
                RDFInflatableUtility.CleanupState(target, c.Props.device);
                Messages.Message(pawn.LabelShort + " removed " + ap.LabelShort + " from " + target.LabelShort + ".", MessageTypeDefOf.TaskCompletion, false);
            };
            remove.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return remove;
        }
    }

    public abstract class ThoughtWorker_RDFInflatableBase : ThoughtWorker
    {
        protected abstract RDFInflatableDevice Device { get; }
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            CompRDFInflatable c = RDFInflatableUtility.WornComp(p, Device);
            if (c == null) return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(RDFInflatableUtility.MoodStage(RDFInflatableUtility.MoodValue(p, c)));
        }
        public override string PostProcessDescription(Pawn p, string description)
        {
            string baseText = base.PostProcessDescription(p, description);
            CompRDFInflatable c = RDFInflatableUtility.WornComp(p, Device);
            if (c == null) return baseText;
            return baseText + RDFInflatableUtility.DetailedDescription(p, c);
        }
    }
    public class ThoughtWorker_RDFInflatableAnal : ThoughtWorker_RDFInflatableBase { protected override RDFInflatableDevice Device { get { return RDFInflatableDevice.Anal; } } }
    public class ThoughtWorker_RDFInflatableVaginal : ThoughtWorker_RDFInflatableBase { protected override RDFInflatableDevice Device { get { return RDFInflatableDevice.Vaginal; } } }
    public class ThoughtWorker_RDFInflatableUrethral : ThoughtWorker_RDFInflatableBase { protected override RDFInflatableDevice Device { get { return RDFInflatableDevice.Urethral; } } }
    public class ThoughtWorker_RDFInflatableGag : ThoughtWorker_RDFInflatableBase { protected override RDFInflatableDevice Device { get { return RDFInflatableDevice.Gag; } } }
    public class ThoughtWorker_RDFInflatableNipple : ThoughtWorker_RDFInflatableBase { protected override RDFInflatableDevice Device { get { return RDFInflatableDevice.Nipple; } } }
}
