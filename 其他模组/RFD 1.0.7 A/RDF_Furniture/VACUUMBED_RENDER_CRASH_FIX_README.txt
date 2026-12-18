RDF Furniture — Vacuum Bed Render Crash Fix
Date: 2026-09-13
Basis: current RDF_Furniture.zip supplied in chat

Observed crash:
- sleeper first rendered normally
- sleeper later disappeared
- waking/standing caused hitch + game crash
- Player.log flooded with PawnRenderTree Queue/Array exceptions

Fix:
- Building_VacuumBed no longer calls Pawn.DynamicDrawPhaseAt from inside its own
  DynamicDrawPhaseAt.
- RimWorld/Vanilla now renders the sleeping pawn exactly once.
- RDF_VacuumBedSingle and RDF_VacuumBedDouble use bed_showSleeperBody=true.
- The RDF taut membrane is still drawn by the bed after normal bed drawing.
- Vacuum Cube is unchanged.
- Mood / power / sleeper-slot / normalization logic is unchanged.

Install:
1. Replace/copy this RDF_Furniture folder over the installed RDF_Furniture.
2. CLOSE RimWorld.
3. Run BUILD_VACUUMBED_RENDER_CRASH_FIX.bat.
4. Wait for BUILD SUCCESSFUL.
5. Test both single and double vacuum beds, including forced wake-up.

The compiler writes directly to:
Modules\Furniture\Base\Assemblies\RDFFurniture.dll

It first backs up the old DLL as:
Modules\Furniture\Base\Assemblies\RDFFurniture.PRE_VACUUMBED_RENDER_FIX.dll
