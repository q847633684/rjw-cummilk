RDF Clothes — DollMask with Gag compiler fix
Date: 2026-09-13

Copy this RDF_Clothes folder over the installed RimWorld\Mods\RDF_Clothes folder.
Then double-click Compile.bat.

The compiler rebuilds Modules\Clothes\Base\Assemblies\RDF.Clothes.dll from all
final Clothes source files, including DollMaskGagSystem.cs.

Expected success message:
  Compilation finished successfully.

The script verifies that the new DLL contains:
  CompProperties_RDFDollMaskGagControl
  ThoughtWorker_RDFDollMaskGagInflatable

The existing DLL is backed up as RDF.Clothes.PRE_DOLLMASKGAG.dll before replacement.
On any compile failure, the existing DLL is left untouched.

If it fails, upload Compile.log from the RDF_Clothes folder.


v4 / RimWorld 1.6 correction:
- RDFAnythingOutfitFix.cs updated from legacy Outfit to RimWorld 1.6 ApparelPolicy.
- Fixes CS0246 at source lines 28 and 66.
