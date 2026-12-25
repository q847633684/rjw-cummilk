using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace KCDsPiercings;
    public class CompProperties_JewelryInstall : CompProperties
    {
        public CompProperties_JewelryInstall()
        {
            compClass = typeof(CompJewelryInstall);
        }
    }

    /// <summary>
    /// The item-first way to order a piercing: select a piece of jewelry, pick a pawn, pick a site.
    ///
    /// The health tab route still exists; with several empty holes on one part it asks which hole.
    /// This one means "a piece like this one". It matters because stud and ring are deliberately
    /// identical apart from flavour, so without it a player who crafts rings because they prefer
    /// rings has no way to see one actually used.
    ///
    /// The bill produced is a Bill_InstallPiercingJewelry, cancellable from the health tab like any
    /// other. It stores the chosen piercing loadID and a narrowed ingredientFilter.
    /// </summary>
    public class CompJewelryInstall : ThingComp
    {
        readonly List<Hediff_Piercing> holeScratch = new();

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Map == null)
            {
                yield break;
            }

            bool chainOnly = PiercingJewelryHelper.IsChainJewelry(parent.def);
            yield return new Command_Action
            {
                defaultLabel = chainOnly
                    ? "KCD_InstallChainOnPiercing".Translate()
                    : "KCD_InstallAsPiercing".Translate(),
                defaultDesc = chainOnly
                    ? "KCD_InstallChainOnPiercingDesc".Translate(parent.LabelNoCount.Named("JEWELRY"))
                    : "KCD_InstallAsPiercingDesc".Translate(parent.LabelNoCount.Named("JEWELRY")),
                icon = parent.def.uiIcon,
                defaultIconColor = parent.DrawColor,
                groupKey = GroupKey(),
                action = OpenPawnMenu,
            };
        }

        /// <summary>
        /// Command.GroupsWith merges buttons whose hotkey, label, icon AND groupKey all match. Every
        /// jewelry type currently shares one placeholder texture and this label, so without a
        /// distinct key here a selected stud and ring would collapse into a single button that then
        /// acted on only one of them.
        ///
        /// Keying on def AND quality means anything that does merge is genuinely interchangeable,
        /// since those two are exactly what the bill ends up constraining.
        /// </summary>
        private int GroupKey()
        {
            int quality = parent.TryGetQuality(out QualityCategory q) ? (int)q : 0;
            return 8610000 + (parent.def.shortHash * 16) + quality;
        }

        private void OpenPawnMenu()
        {
            var options = new List<FloatMenuOption>();

            foreach (Pawn pawn in EligiblePawns())
            {
                Pawn target = pawn;
                List<FloatMenuOption> sites = SiteOptions(target);

                if (sites.Count > 0)
                {
                    options.Add(new FloatMenuOption(
                        target.LabelShortCap,
                        () => Find.WindowStack.Add(new FloatMenu(sites))));
                }
                else
                {
                    // Shown greyed rather than hidden. "This pawn is missing" is a worse experience
                    // than "this pawn is here and here is why you cannot pick them", especially for
                    // the leash rule, which is invisible everywhere else in the UI.
                    options.Add(new FloatMenuOption(
                        target.LabelShortCap + " (" + IneligibleReason(target) + ")",
                        null));
                }
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("KCD_NoEligiblePawns".Translate(), null));
            }

            // FloatMenu then stable-sorts by priority, so greyed-out pawns still sink below the
            // eligible ones, each group alphabetical.
            options.SortBy(option => option.Label);

            Find.WindowStack.Add(new FloatMenu(options));
        }

        /// <summary>
        /// Colonists, slaves and prisoners on this map.
        ///
        /// Written as an explicit predicate rather than using MapPawns.FreeColonistsAndPrisonersSpawned
        /// because that property's treatment of slaves is subtle. Slaves are in the player faction;
        /// prisoners keep their own faction and are identified by IsPrisonerOfColony.
        /// </summary>
        private IEnumerable<Pawn> EligiblePawns()
        {
            foreach (Pawn pawn in parent.Map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.Dead || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                {
                    continue;
                }

                if (pawn.Faction == Faction.OfPlayer || pawn.IsPrisonerOfColony)
                {
                    yield return pawn;
                }
            }
        }

        private string IneligibleReason(Pawn pawn)
        {
            if (JewelryUtility.WouldBreakUniqueLimit(pawn, parent.def))
            {
                return "KCD_AlreadyWearsThisJewelry".Translate();
            }

            return "KCD_NoSiteAcceptsJewelry".Translate();
        }

        /// <summary>
        /// Every site on this pawn that would take this jewelry.
        ///
        /// Deliberately reuses the existing gates rather than re-deriving them: fixedIngredientFilter
        /// answers "does this recipe accept this jewelry", AvailableOnNow answers anatomy and
        /// whether any hole on the part can take some allowed jewelry, then parent.def is checked
        /// against every piercing on that part because several KCD holes share one BodyPartRecord.
        /// </summary>
        private List<FloatMenuOption> SiteOptions(Pawn pawn)
        {
            var options = new List<FloatMenuOption>();

            // Caught before enumerating sites: a one-per-pawn piece rules out the whole pawn, not a
            // particular site. Catching it here also means the surgery-time refusal in
            // Recipe_CosmeticSurgery becomes a fallback for the health tab rather than the normal
            // way a player discovers the rule.
            if (JewelryUtility.WouldBreakUniqueLimit(pawn, parent.def))
            {
                return options;
            }

            if (PiercingJewelryHelper.IsChainJewelry(parent.def))
            {
                AppendChainRouteOptions(pawn, options);
                return options;
            }

            foreach (RecipeDef recipe in pawn.def.AllRecipes)
            {
                if (!recipe.AvailableNow) continue;
                if (recipe.defName != "KCD_Install_Jewelry_On_Piercing") continue;
                if (recipe.fixedIngredientFilter == null || !recipe.fixedIngredientFilter.Allows(parent.def))
                    continue;
                if (recipe.Worker is not Recipe_InstallPiercingJewelry worker) continue;
                if (!recipe.Worker.AvailableReport(pawn).Accepted) continue;

                foreach (BodyPartRecord part in worker.GetPartsToApplyOn(pawn, recipe))
                {
                    if (!recipe.AvailableOnNow(pawn, part)) continue;
                    Recipe_InstallPiercingJewelry.CollectInstallablePiercingsOnPart(pawn, part, parent.def, holeScratch);
                    if (holeScratch.Count == 0) continue;
                    string baseLabel = worker.GetLabelWhenUsedOn(pawn, part).CapitalizeFirst();
                    if (part != null && !recipe.hideBodyPartNames)
                        baseLabel += " (" + part.Label + ")";
                    RecipeDef chosenRecipe = recipe;
                    BodyPartRecord chosenPart = part;
                    for (int hi = 0; hi < holeScratch.Count; hi++)
                    {
                        Hediff_Piercing piercing = holeScratch[hi];
                        int loadId = piercing.loadID;
                        string label = holeScratch.Count > 1
                            ? baseLabel + ": " + Recipe_InstallPiercingJewelry.HoleOptionLabel(piercing, hi + 1, holeScratch.Count, includePart: false)
                            : baseLabel;
                        if (TryGetJewelryBlockReason(pawn, chosenPart, out string blockReason))
                            options.Add(new FloatMenuOption(label + " (" + blockReason + ")", null));
                        else
                            options.Add(new FloatMenuOption(label, () => CreateBill(pawn, chosenRecipe, chosenPart, loadId)));
                    }
                }
            }

            return options;
        }

        void AppendChainRouteOptions(Pawn pawn, List<FloatMenuOption> options)
        {
            TryChainRouteOption(pawn, options, "KCD_Attach_Chain_NipplesBoth", "KCD_ChainRoute_NipplesBoth");
            TryChainRouteOption(pawn, options, "KCD_Attach_Chain_NippleLeft", "KCD_ChainRoute_NippleLeft");
            TryChainRouteOption(pawn, options, "KCD_Attach_Chain_NippleRight", "KCD_ChainRoute_NippleRight");
            TryChainRouteOption(pawn, options, "KCD_Attach_Chain_Nipples_VCH", "KCD_ChainRoute_NipplesVch");
        }

        void TryChainRouteOption(Pawn pawn, List<FloatMenuOption> options, string recipeDefName, string labelKey)
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(recipeDefName);
            if (recipe?.Worker is not Recipe_InstallPiercingJewelry) return;
            if (!pawn.IsAdult()) return;
            if (!recipe.Worker.AvailableReport(pawn).Accepted) return;
            var route = recipe.GetModExtension<ChainRouteExtension>();
            if (route == null || !ChainInstallHelper.RouteAvailable(pawn, route.route, parent.def)) return;
            // 优先挂接真实左右乳头叶节点，回退 Chest / corePart
            BodyPartRecord anchor = null;
            if (recipeDefName == "KCD_Attach_Chain_NippleLeft")
                anchor = MilkCum.Milk.Fluids.RjwBodyPartLookup.LeftNipple != null
                    ? pawn.RaceProps.body?.AllParts?.Find(p => p.def == MilkCum.Milk.Fluids.RjwBodyPartLookup.LeftNipple) : null;
            else if (recipeDefName == "KCD_Attach_Chain_NippleRight")
                anchor = MilkCum.Milk.Fluids.RjwBodyPartLookup.RightNipple != null
                    ? pawn.RaceProps.body?.AllParts?.Find(p => p.def == MilkCum.Milk.Fluids.RjwBodyPartLookup.RightNipple) : null;
            anchor ??= pawn.RaceProps.body?.AllParts?.Find(p => p.def.defName == "Chest")
                ?? pawn.RaceProps.body?.corePart;
            if (anchor == null) return;
            if (TryGetJewelryBlockReason(pawn, anchor, out string blockReason))
                options.Add(new FloatMenuOption(labelKey.Translate() + " (" + blockReason + ")", null));
            else
                options.Add(new FloatMenuOption(labelKey.Translate(), () => CreateBill(pawn, recipe, anchor, -1)));
        }

        static bool TryGetJewelryBlockReason(Pawn target, BodyPartRecord part, out string reason)
        {
            reason = null;
            if (target == null || part == null) return false;
            var port = MilkCum.Milk.Permissions.BodyPortResolver.ResolvePortFromBodyPart(part);
            if (port == MilkCum.Milk.Data.UnifiedBodyPort.None) return false;
            Pawn selActor = Find.Selector?.SingleSelectedThing as Pawn ?? target;
            var facts = MilkCum.Milk.Permissions.BodyPortResolver.GetPortFacts(target, port, selActor);
            if ((facts.IsOpen && !facts.HasAnyPartOrInnerLock) || MilkCum.Milk.Permissions.BodyPortResolver.IsAuthorizedKeyholder(selActor, target, port))
                return false;
            reason = (facts.FailReasonKey ?? "MilkCum.FailBreastChastityLocked").Translate();
            return true;
        }

        /// <summary>
        /// Orders the surgery and narrows it to jewelry like this piece.
        ///
        /// The bill's own filter is intersected with the recipe's fixedIngredientFilter (see
        /// Bill.IsFixedOrAllowedIngredient), so this can only ever narrow what the site already
        /// accepts, never widen it.
        ///
        /// Note this constrains by TYPE and QUALITY, not to this exact object: the doctor may well
        /// fetch a different ring of the same quality. Pinning the object itself would mean
        /// Bill_Medical.uniqueRequiredIngredients, which is added on top of the recipe's own
        /// ingredients rather than substituting for them, and would therefore consume two.
        /// </summary>
        private void CreateBill(Pawn pawn, RecipeDef recipe, BodyPartRecord part, int piercingLoadId)
        {
            JewelrySurgeryBillUtility.SetPending(pawn, part, piercingLoadId);
            Bill_Medical bill = HealthCardUtility.CreateSurgeryBill(pawn, recipe, part);

            // Medicine has to be allowed back in. SetDisallowAll clears everything, and a surgery
            // that can never find medicine simply never happens, which reads as the narrowing
            // itself being broken rather than as a missing ingredient.
            bill.ingredientFilter.SetDisallowAll();
            bill.ingredientFilter.SetAllow(ThingCategoryDefOf.Medicine, true);
            bill.ingredientFilter.SetAllow(parent.def, true);

            // Quality is the one property beyond the def that ThingFilter can express: Allows(Thing)
            // checks allowedQualities but has no notion of what a thing is made of. Material is
            // therefore unconstrained, which costs nothing today since it only feeds the hediff
            // label and market value, not any stat.
            if (parent.TryGetQuality(out QualityCategory quality))
            {
                bill.ingredientFilter.AllowedQualityLevels =
                    new QualityRange(quality, QualityCategory.Legendary);
            }
        }
    }
