RDF Robotics v0.2a13 - Comfort normal-role animation fix

Cause confirmed by v0.2a12 diagnostics + RJW 6.0.3 Mod Basis source:
- Comfort Drone: PawnTest_RJWCanFuck = TRUE
- Comfort Drone: PawnTest_RJWCanBeFucked = FALSE
- Reverse works because the drone occupies the active/penetrating actor role.
- Normal Have Sex fails because RJW can_be_fucked() requires
  MechanoidsCompatibility.IsMechanoidSexy() for mechanoids.

Fix:
- Keep v0.2a11 Human/Humanlike/Race + safe BodyType animation bridge.
- Add a narrow postfix to RJW MechanoidsCompatibility.IsMechanoidSexy(Pawn).
- ONLY Comfort Drone Mk-I/II/III are accepted by that receptive-mech gate.
- Other RDF drone families are unchanged.
- Real Biotech mech race/AI/RaceProps remain unchanged.

BUILD:
1. Copy RDF_Robotics over the existing RDF_Robotics folder and replace files.
2. Run BUILD_RDF_ROBOTICS_v0.2a13.bat.
3. Wait for BUILD COMPLETE.
4. Start RimWorld.

EXPECTED LOG:
[RDF Robotics] v0.2a13 Comfort receptive-mech bridge active: RJW MechanoidsCompatibility accepts Comfort Mk-I/II/III as receptive partners.

TEST:
A) Colonist -> right click Comfort Drone -> Have Sex (normal)
B) Colonist -> right click Comfort Drone -> Reverse Sex
Both should now be eligible for real Rimworld Animations selection.
