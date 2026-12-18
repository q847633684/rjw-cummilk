RDF Genes — Apparel Hoarding Fix
2026-09-12

Problem
-------
Gene_RDFBodyShape called EnforceFullBodyEquipmentRules every 250 ticks.
The old rule treated EVERY RDF_Gene_Body_* gene as an apparel-incompatible
whole-body replacement. Normal humanoid RDF body shapes therefore had worn
clothing removed again and again. Removed apparel was moved into inventory,
which could produce the reported shoes/backpacks/clothes hoarding loop.

Fix
---
1. Normal humanoid RDF body-shape genes are clothing-compatible again:
   - RDF_Gene_Body_DollFigureStandard
   - RDF_Gene_Body_CurvyDoll
   - RDF_Gene_Body_PlushDoll
   - RDF_Gene_Body_VoluptuousDoll
   - RDF_Gene_Body_DisplayDoll

   These pawns keep normal RimWorld/Sized Apparel clothing and armor behavior.
   Their GeneDef descriptions were corrected accordingly.

2. Apparel restriction remains only for the three genuinely non-standard
   whole-body families:
   - RDF_Gene_Body_RubberBitch
   - RDF_Gene_Body_CentauressSentient (Dollmare)
   - RDF_Gene_Body_SentientDisplayDoll

3. For those three special bodies, ApparelUtility.HasPartsToWear(Pawn, ThingDef)
   is patched so normal apparel AI sees the clothing as incompatible BEFORE it
   chooses/equips it. This prevents the repeated equip -> forced removal loop.

4. Old-save cleanup for special bodies is retained. If incompatible apparel is
   already worn, it is removed. On-map items are placed nearby instead of being
   pushed straight into inventory. Off-map/caravan items fall back to inventory
   so player gear is not silently destroyed.

5. Sentient Display Doll ranged-only primary-weapon behavior remains unchanged.

Compile
-------
Copy the patch/full package over the current RDF Genes folder and run Compile.bat.
The window stays open on success or failure and Compile.log is always written.
The working RDFGenes.dll is replaced only after a successful build and a sanity
check confirms the hoarding-fix methods are present.
