RDF Clothes v0.3ar — Apparel Cleanup Test

This build is based on the runtime-working v0.3aq line.

Changes:
- All RDF Clothes Thought labels/descriptions were rewritten into one direct,
  explicitly suggestive voice. Mood numbers and Thought mechanics are unchanged.
- Dynamic Inflatable Thought details now use the same direct wording.
- Fixed-material advanced RDF apparel now uses the canonical Nekonomicon.Latex
  resource ThingDef `Latex` instead of vanilla Cloth:
    * RDF vacuum suit: 55 Latex
    * RDF vacuum helmet: 18 Latex
    * RDF armored vacuum suit: 45 Latex
    * RDF armored vacuum helmet: 12 Latex
    * RDF pet suit: 300 Latex
- Nekonomicon.Latex is now declared as a dependency/load-after requirement.
- Historical QA folders, obsolete test notes and stale source documentation were
  removed from the distribution.
- The normal-clothes XML filename was cleaned from the old v0.3ag_TEST name.

Unchanged:
- v0.3aq Inflatable item-persistence / OptimizeApparel fix
- Inflatable sizes, adaptation, automatic mode, locking and external removal
- RJW slot blocking
- Gag EatingSpeed / Talking mechanics
- Breathplay mechanics and Mood values
- Approved apparel textures
- Dollsuit/Vacsuit/PetSuit gameplay logic except the requested Cloth -> Latex recipe material change

Compile:
Install the folder under RimWorld/Mods and double-click BUILD.bat.
