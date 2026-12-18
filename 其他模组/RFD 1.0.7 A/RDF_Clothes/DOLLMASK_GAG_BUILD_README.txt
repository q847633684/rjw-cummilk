RDF DollMask with Gag — functional expansion (SOURCE BUILD REQUIRED)
Date: 2026-09-11

Implemented source/assets:
- 3 control modes: Player Control, Colonist Control, Automatic.
- 4 functional states: Deactivated, Inflatable Gag, Thrusting Penis Gag, Filling Gag.
- Automatic cycles ONLY the three active modes; Deactivated is never in the Automatic cycle.
- Colonist Control uses the existing RDF breathplay/gag preference resolver; strong aversion chooses Deactivated.
- Internal View ON/OFF gizmo is visual only. Deactivated always shows no floating view.
- 3 exact 16-frame internal-view sequences, extracted from the user-approved composites.
- Inflatable Hediff: Talking x0.30, EatingSpeed x0.70.
- Thrusting Hediff: Talking max 0, EatingSpeed x0.30.
- Filling Hediff: Talking max 0, EatingSpeed x0.20, Breathing x0.60.
- Three additional mode-specific Thoughts, using the existing four-stage RDF preference band.
- Existing general DollMaskGag Thought rewritten to describe the base/static gag instead of a specific active function.
- Thrusting Penis Gag: for adult pawns with positive preference only, Sex Need is lowered faster; RJW still decides when/with whom sex interactions occur.
- Functional sexual modes are forced Deactivated for pawns with biological age below 18.
- Functional Hediffs are cleaned up when the mask is removed or no longer worn.
- Existing eye overlay, mask textures and all unrelated Clothes systems remain untouched.

IMPORTANT:
This patch contains new C# types referenced by XML. Do NOT install the XML/source patch with the old RDF.Clothes.dll.
Recompile Source/RDF.Clothes including DollMaskGagSystem.cs into RDF.Clothes.dll first, then copy the resulting DLL together with the included Defs/Textures.
