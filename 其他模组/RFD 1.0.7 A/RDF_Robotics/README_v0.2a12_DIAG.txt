RDF Robotics v0.2a12-DIAG

PURPOSE
This is a diagnostic build, not a new permissive animation fix.
It keeps the working v0.2a11 Human/Humanlike/Race/BodyType bridge and adds logging only.

WHAT IT LOGS
- every Rimworld Animations PawnTest_* bool result that actually receives an RDF Drone
- final TRUE/FALSE after all Harmony patches
- RJW SexBaseInitiator Start/End methods when those methods exist in the installed RJW build
- number and names of PawnTest probes successfully installed

IT DOES NOT
- force RJWCanFuck / RJWCanBeFucked true
- change drone anatomy
- change real RaceProps / mech status / AI / Mechanitor behavior
- select a different InteractionDef

INSTALL / BUILD
1. Copy this RDF_Robotics folder over RimWorld\Mods\RDF_Robotics and replace files.
2. Double-click BUILD_RDF_ROBOTICS_v0.2a12_DIAG.bat.
3. Wait for BUILD COMPLETE.
4. Start RimWorld.
5. Test once: Comfort Drone + normal colonist.
6. Test once: Comfort Drone + Living Display Doll.
7. Let each scene run for several seconds, then quit RimWorld normally.
8. Send the fresh Player.log to ChatGPT.

EXPECTED STARTUP LINES
[RDF Robotics] v0.2a12-DIAG RDF Drone animation bridge active: Human/humanlike race alias + safe BodyType bypass + diagnostic probes.
[RDF Robotics DIAG v0.2a12] Installed PawnTest probes=...

IMPORTANT RUNTIME LINES
[RDF Robotics DIAG v0.2a12] Rimworld_Animations.PawnTest_....PawnTest pawn=RDF_ComfortDrone_... => TRUE/FALSE
[RDF Robotics DIAG v0.2a12] SEXJOB ENTER/EXIT ...

A FALSE PawnTest line is the likely blocker. If there are no PawnTest lines during a scene, the handoff is failing before the animation selector reaches its PawnTest stage.
