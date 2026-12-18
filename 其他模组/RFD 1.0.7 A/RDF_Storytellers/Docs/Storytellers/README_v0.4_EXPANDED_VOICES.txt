RDF STORYTELLERS v0.4 - EXPANDED + VOICED COMMENTARY
====================================================

WHAT CHANGED
- Expanded PlayDrone and Mistress line pools for all currently-supported events.
- Expanded Cassandra, Phoebe and Randy text-only line pools.
- Bundled matching synthetic voice clips for PlayDrone and Mistress.
- New Mod Settings toggle: "Enable PlayDrone / Mistress voice lines".
- Voice audio is tied to the exact randomly-selected text line, so the spoken line
  matches the message shown on screen.
- Existing storyteller pacing, vanilla raid support, RDF Events weighting, and
  commentary start/end tracking are preserved.

CURRENTLY VOICED
PlayDrone and Mistress have matching voice audio for:
- RaidEnemy (start/end)
- Pink Latex Fog (start/end)
- Black Latex Fog (start/end)
- Latex Flooding (start/end)
- Latex Geysers (start)
- Creature Migration (start/end)
- Doll Migration (start/end)
- Doll Raid (start/end)
- Facehugger Infestation (start)
- Wiggler Infestation (start)
- Feral Pulse (start/end)
- Meteorite Impact (start)
- Resource Pod Crash (start)
- Trader Caravan Arrival (start)

NOT VOICED YET
RDF_DronePulseIncident and RDF_Mimic remain future text placeholders only.
When those incidents are implemented in RDF Events, their final lines/audio can
be added without changing the commentary framework.

VOICE STYLE
- PlayDrone: higher, quicker, playful synthetic voice.
- Mistress: lower, slower, commanding synthetic voice.
The included OGG files are intentionally self-contained and can be replaced
one-for-one later if a different voice pack is preferred.

BUILD
Run Build.bat.
Successful output:
  Assemblies\RDF.Storytellers.dll

Expected startup log:
  [RDF Storytellers] v0.4 expanded voiced commentary installed.

The audio files and SoundDefs do not require compilation; only the C# commentary
assembly needs to be built.


SUPERSEDED IN v0.4a: the bundled synthetic OGG voice files are removed and replaced by locally generated human-style Windows WAV voices. See README_v0.4a_HUMAN_VOICES.txt.
