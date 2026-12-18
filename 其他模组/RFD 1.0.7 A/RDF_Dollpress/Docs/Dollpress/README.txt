RUBBER DOLL FACTORY - DOLLPRESS
v0.3c1a Developer-Cleanup Release
RimWorld 1.6
================================

STATUS
------
This package is the cleaned source/EasyCompile release based on the confirmed
v0.3c0b runtime baseline.

v0.3c1 intentionally contains NO new gameplay logic.

CORE CONTENT
------------
1. RDF Latex Wrapped
   - temporary wrapped state
   - second-colonist wrapping and unwrapping
   - wrapped pawn remains the same pawn
   - normal apparel/equipment use blocked while wrapped

2. RDF Pressed Doll
   - permanent Doll Press transformation
   - same pawn/identity/skills/memories/relationships preserved
   - approved A7 shell renderer
   - shell color
   - Rubber shell anatomy
   - ownership and owner policies
   - owner-service and third-party-service permissions
   - owner-synchronized sleep
   - restricted work whitelist
   - Thoughts/Memories and precision RJW resolver
   - normal pawn trading support

DOLL PRESS
----------
The RDF Doll Press is based on the Vanilla Biotech Growth Vat geometry.

Cycle:
- target drops worn Apparel before chamber entry
- pawn is visibly contained in the vat
- pink liquid latex rises through the chamber
- shell forms/cures
- target exits as a permanent Pressed Doll

Cost per cycle:
    200 Latex

The resource is the normal:
    ThingDef = Latex

No Latex tanks or pipes are used.

RESEARCH
--------
Research:
    RDF_DollPressResearch
Label:
    RDF doll pressing
Tab:
    RDF_Research

Prerequisites:
    RDF_ProductionResearch
    GrowthVats

OWNERSHIP
---------
Unclaimed:
    eligible player colonist -> right-click Doll -> Claim ownership

Transfer:
    current owner -> right-click owned Doll
    -> Transfer ownership...
    -> choose eligible new owner

Sale:
    Pressed Dolls can appear in normal RimWorld pawn-capable trade.
    RDF ownership is cleared when the sale actually executes.
    The Doll remains permanently Pressed.

THIRD-PARTY SERVICE
-------------------
Owner control panel:
    Third-party service: Permitted
or:
    Third-party service: Owner only

When Permitted:
- non-owner RJW Have Sex With can target the Doll
- the Doll's own attraction veto is bypassed
- GettingQuickie receiver authorization remains valid through the live policy pass

The other colonist's own RJW attraction rules are not globally overridden.

WORK WHITELIST
--------------
Pressed Dolls can normally perform only:
- Childcare
- Rescue
- Hauling / carrying
- Cleaning
- separately authorized service actions

Violence remains disabled.

BUILD
-----
Run:
    BUILD.bat

The EasyCompile script:
- finds RimWorld
- finds the legacy .NET C# compiler
- finds Harmony
- compiles RDF.Wrapped.dll
- writes Compile.log
- writes LastBuildResult.txt
- shows a large SUCCESS / FAILED result
- waits for an explicit keypress before closing

Output:
    Assemblies/RDF.Wrapped.dll

DEPENDENCIES
------------
Required:
- Harmony
- Latex / Nekonomicon.Latex
- Biotech

This source build also contains soft/reflective compatibility for the RDF/RJW
systems already used by the confirmed runtime baseline.

CLEANUP NOTES
-------------
Removed from this package:
- old compile-fix notes
- obsolete test-plan documents
- old visual previews
- legacy first-pass full-body Wrapped sprites
- unused pre-A7 Pressed Doll backups
- historical source-sheet copies not used at runtime

Retained:
- current runtime textures
- A7 and A7Tint shell textures
- Wrapping Spot and band-mask textures
- Growth Vat RDF overlays and 12 fill frames
- current source
- EasyCompile
- final validation/test documentation


v0.3c1a — DEVELOPER UI CLEANUP
================================

Removed from the production release:
- Doll Press Finish Cycle developer gizmo
- Doll Press Abort Cycle developer gizmo
- Apply Wrapped developer gizmo
- Remove Wrapped developer gizmo
- Apply Pressed Doll developer gizmo
- DevMode / ShowDevGizmos exposure logic
- XML development labels

Retained intentionally:
- normal RDF owner control-panel gizmo
- normal gameplay FloatMenu actions
- Claim / ownership transfer
- Wrapping / Unwrapping
- Doll Press operation

No gameplay behavior was changed.
