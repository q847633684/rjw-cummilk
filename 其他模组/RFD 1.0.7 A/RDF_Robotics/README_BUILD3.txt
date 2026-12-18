RDF Robotics v0.2a11 BUILD3

This build wrapper fixes two Windows legacy csc.exe issues:
1. BUILD1: /langversion:latest was unsupported by the .NET Framework compiler.
2. BUILD2: csc.exe loaded its own framework references while the script also passed RimWorld's copies, causing CS1703 duplicate assembly errors.

BUILD3 uses:
  /langversion:5
  /noconfig
  /nostdlib+
and explicitly references RimWorldWin64_Data\Managed plus Harmony and RJW.

Usage:
1. Copy this RDF_Robotics folder over the existing mod folder and replace files.
2. Run BUILD_RDF_ROBOTICS_v0.2a11.bat.
3. Wait for BUILD COMPLETE.
4. Start RimWorld and test the Comfort Drone interaction.
