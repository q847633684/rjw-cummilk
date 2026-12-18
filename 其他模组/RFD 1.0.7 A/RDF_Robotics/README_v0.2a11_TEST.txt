RDF Robotics v0.2a11 - BodyType Animation Fix

WHAT CHANGED
- Adds an RDF-drone-only compatibility bridge for Rimworld Animations PawnTest_BodyType.
- Keeps the existing RJW is_human, PawnTest_Humanlike and PawnTest_Race bridges.
- Does not change the drones' actual mech race, AI, Mechanitor behavior, anatomy, or defs.

BUILD
1. Copy/replace this RDF_Robotics folder into RimWorld\Mods\RDF_Robotics (as you already did).
2. Double-click BUILD_RDF_ROBOTICS_v0.2a11.bat.
3. Wait for BUILD COMPLETE.
4. Start RimWorld and test Comfort Drone -> right click -> Have Sex with Colonist.

NOTE ABOUT THE FIRST BUILD SCRIPT
If you previously saw CS1617 saying /langversion:latest is invalid, that was a build-script compatibility issue with the legacy .NET Framework compiler. This package uses /langversion:5, which matches the source and that compiler.

EXPECTED PLAYER.LOG LINE
[RDF Robotics] v0.2a11 RDF Drone animation bridge active: Human/humanlike race alias + safe BodyType bypass for all Mk-I/II/III drone families.
