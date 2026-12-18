using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using RJWQuirks;

namespace ShinyExpansion
{
    public enum LatexSatisfactionSource
    {
        None = 0,
        Clothing = 1,
        Vacbed = 2
    }

    public class Need_LatexLover : Need
    {
        // Vacbed: fastest fill, can reach full need
        private const float VacbedSatisfactionPerInterval = 0.048f; // was 0.08; -40%
        private const float VacbedComfortPerInterval = 0.025f;
        private const float VacbedMaxLevel = 1f;

        // Clothing rate/max derived from body-part coverage (see CoverageScore)
        private const float ClothingRatePerCoverage = 0.027f; // was 0.045; -40%
        private const float ClothingRateFloor = 0.0024f; // was 0.004; -40%
        private const float ClothingMaxFromCoverage = 0.75f; // maxLevel ~= floor + coverage * this
        private const float ClothingMaxFloor = 0.28f;
        private const float ClothingMaxCap = 0.98f; // clothing alone never quite 1.0
        private const float ClothingRateCap = 0.036f; // was 0.06; -40%, still below vacbed

        private const int TicksPerHour = 2500;
        private const float RecentLatexHours = 8f;
        private const float LongWithoutLatexHours = 12f;
        private const float InLatexFallFactor = 0f;
        private const float RecentFallFactor = 0.5f;
        private const float LongFallFactor = 1.75f;

        private int lastLatexTick = -999999;
        private LatexSatisfactionSource lastSource = LatexSatisfactionSource.None;

        public Need_LatexLover(Pawn pawn) : base(pawn)
        {
            this.threshPercents = new List<float> { 0.10f, 0.30f, 0.60f, 0.90f };
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref this.lastLatexTick, "lastLatexTick", -999999);
            Scribe_Values.Look(ref this.lastSource, "lastLatexSource", LatexSatisfactionSource.None);
        }

        public override void SetInitialLevel()
        {
            this.CurLevel = 0.5f;
        }

        public override bool ShowOnNeedList => HasLatexLoverQuirk(this.pawn);

        public LatexSatisfactionSource LastSource => this.lastSource;

        public float HoursSinceLastLatex
        {
            get
            {
                int ticks = Find.TickManager.TicksGame - this.lastLatexTick;
                if (ticks < 0) ticks = 0;
                return ticks / (float)TicksPerHour;
            }
        }

        public override void NeedInterval()
        {
            if (this.IsFrozen)
                return;
            if (!HasLatexLoverQuirk(this.pawn))
                return;

            bool inVacbed = IsBoundInLatexVacbed(this.pawn);
            bool inClothing = !inVacbed && IsWearingLatexClothing(this.pawn);
            bool inLatex = inVacbed || inClothing;

            if (inLatex)
                this.lastLatexTick = Find.TickManager.TicksGame;

            float fallMult = this.GetFallMultiplier(inLatex);
            this.CurLevel -= this.def.fallPerDay * 0.0025f * fallMult;

            if (inVacbed)
            {
                this.lastSource = LatexSatisfactionSource.Vacbed;
                this.CurLevel = Mathf.Min(VacbedMaxLevel, this.CurLevel + VacbedSatisfactionPerInterval);

                NeedDef comfortDef = DefDatabase<NeedDef>.GetNamedSilentFail("Comfort");
                if (comfortDef != null)
                {
                    Need comfort = this.pawn.needs?.TryGetNeed(comfortDef);
                    if (comfort != null)
                        comfort.CurLevel += VacbedComfortPerInterval;
                }
            }
            else if (inClothing)
            {
                this.lastSource = LatexSatisfactionSource.Clothing;
                if (TryGetLatexClothingSatisfaction(this.pawn, out float rate, out float maxLevel)
                    && this.CurLevel < maxLevel)
                {
                    this.CurLevel = Mathf.Min(maxLevel, this.CurLevel + rate);
                }
            }

        }

        /// <summary>
        /// 0: 0–10%, 1: 11–30%, 2: 31–60%, 3: 61–90%, 4: 91–100%
        /// </summary>
        public static int NeedBand(float pct)
        {
            if (pct < 0.11f) return 0; // 0–10%
            if (pct < 0.31f) return 1; // 11–30%
            if (pct < 0.61f) return 2; // 31–60%
            if (pct < 0.91f) return 3; // 61–90%
            return 4;                  // 91–100%
        }

        private float GetFallMultiplier(bool currentlyInLatex)
        {
            if (currentlyInLatex)
                return InLatexFallFactor;

            float hours = this.HoursSinceLastLatex;
            if (hours <= RecentLatexHours)
                return RecentFallFactor;
            if (hours > LongWithoutLatexHours)
                return LongFallFactor;
            return 1f;
        }

        /// <summary>
        /// Sum coverage of all worn latex pieces → fill rate and ceiling.
        /// Small items (hood, belt) contribute little rate and a low max;
        /// full suits / many slots push rate up and max toward ClothingMaxCap.
        /// </summary>
        public static bool TryGetLatexClothingSatisfaction(Pawn pawn, out float rate, out float maxLevel)
        {
            rate = 0f;
            maxLevel = 0f;
            if (pawn?.apparel?.WornApparel == null)
                return false;

            float coverage = 0f;
            int pieces = 0;
            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                if (!IsLatexApparel(apparel))
                    continue;
                coverage += CoverageScore(apparel.def);
                pieces++;
            }

            if (pieces == 0 || coverage <= 0f)
                return false;

            rate = Mathf.Min(ClothingRateCap, ClothingRateFloor + coverage * ClothingRatePerCoverage);
            maxLevel = Mathf.Clamp(ClothingMaxFloor + coverage * ClothingMaxFromCoverage, ClothingMaxFloor, ClothingMaxCap);
            return true;
        }

        /// <summary>
        /// Approximate how much of the body a latex piece covers.
        /// Full body suit (Torso+Neck+Shoulders+Arms+Legs) ≈ 1.0
        /// Hood (FullHead) ≈ 0.15, belt (Torso only) ≈ 0.35
        /// </summary>
        public static float CoverageScore(ThingDef def)
        {
            if (def?.apparel?.bodyPartGroups == null || def.apparel.bodyPartGroups.Count == 0)
                return 0.2f;

            float score = 0f;
            foreach (BodyPartGroupDef g in def.apparel.bodyPartGroups)
            {
                if (g == null) continue;
                string n = g.defName;
                if (n == "Torso")
                    score += 0.35f;
                else if (n == "Legs")
                    score += 0.25f;
                else if (n == "Arms")
                    score += 0.15f;
                else if (n == "Shoulders")
                    score += 0.10f;
                else if (n == "Neck")
                    score += 0.05f;
                else if (n == "FullHead" || n == "UpperHead" || n == "Head")
                    score += 0.15f;
                else if (n == "Eyes" || n == "Teeth" || n == "Mouth" || n == "Nose")
                    score += 0.05f;
                else if (n == "Hands" || n == "Feet")
                    score += 0.08f;
                else
                    score += 0.05f; // unknown group
            }
            return score;
        }

        public static bool IsLatexApparel(Apparel apparel)
        {
            if (apparel?.def == null) return false;
            string name = apparel.def.defName ?? "";
            if (name.IndexOf("Latex", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (name.IndexOf("BitchSuit", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true; // cyber bitch suit is latex-themed full coverage
            if (apparel.Stuff != null &&
                apparel.Stuff.defName != null &&
                apparel.Stuff.defName.IndexOf("Latex", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        public static bool IsInLatex(Pawn pawn)
        {
            return IsWearingLatexClothing(pawn) || IsBoundInLatexVacbed(pawn);
        }

        public static bool HasLatexLoverQuirk(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return false;
            var tracker = pawn.TryGetComp<ThingComp_QuirkTracker>();
            if (tracker == null) return false;
            if (ShinyExpansionDefOf.LatexLover == null) return false;
            return tracker.HasQuirk(ShinyExpansionDefOf.LatexLover);
        }

        public static bool IsWearingLatexClothing(Pawn pawn)
        {
            if (pawn?.apparel?.WornApparel == null) return false;
            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                if (IsLatexApparel(apparel))
                    return true;
            }
            return false;
        }

        public static bool IsBoundInLatexVacbed(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null) return false;
            if (ShinyExpansionDefOf.LatexVacbed == null) return false;

            try
            {
                var things = pawn.Map.listerThings?.ThingsOfDef(ShinyExpansionDefOf.LatexVacbed);
                if (things == null) return false;
                foreach (var t in things)
                {
                    if (t is Building_LatexVacbed bed && bed.IsSealed && bed.BoundPawn == pawn)
                        return true;
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        public static Building_LatexVacbed GetBoundVacbed(Pawn pawn)
        {
            if (pawn?.Map == null || ShinyExpansionDefOf.LatexVacbed == null) return null;
            try
            {
                var things = pawn.Map.listerThings?.ThingsOfDef(ShinyExpansionDefOf.LatexVacbed);
                if (things == null) return null;
                foreach (var t in things)
                {
                    if (t is Building_LatexVacbed bed && bed.IsSealed && bed.BoundPawn == pawn)
                        return bed;
                }
            }
            catch { }
            return null;
        }

        public static bool IsInsideLatexVacbed(Pawn pawn) => IsBoundInLatexVacbed(pawn);
    }
}
