RDF Clothes — FINAL genital texture cleanup
Date: 2026-09-13

AUDIT RESULT
The complete SizedApparel/ApparelBodyParts tree was audited.

Unintended genital/anatomy texture families were found in exactly FOUR normal
RDF clothing folders:
- RDF_Underwear
- RDF_Hotpants
- RDF_Leggings
- RDF_LatexPants

The same families also exist in RDF_Dollsuit, but those are INTENTIONAL and are
therefore explicitly excluded from this cleanup.

Complete unwanted families found on each of the four normal garments:
- Penis
- HorsePenis
- DragonPenis
- DogPenis
- DemonPenis
- CatPenis
- OrcPenis
- BionicPenis
- ArchotechPenis
- HydraulicPenis
- OvipositorM
- SlimeTentacles

On the recovered master there are 90 PNGs per family, i.e.:
12 families x 90 = 1080 unwanted files per garment
4 garments = 4320 unwanted genital/anatomy PNGs total.

PRESERVED
- Dollsuit anatomy files
- Base_* clothing fit textures
- Breasts_* dynamic fit textures
- Belly_* dynamic pregnancy/inflation fit textures
- every other RDF Clothes file
- DLLs / Source / Defs are untouched

HOW TO APPLY
1. Copy this RDF_Clothes folder over your installed RDF_Clothes folder.
2. Run:
     Apply_Genital_Texture_Cleanup.bat
3. The cleanup MOVES the unwanted files out of the mod into a sibling backup:
     RDF_Clothes_GenitalTextureBackup_<timestamp>
4. After you have tested the game, you can delete that backup manually.

This is a file cleanup only. No compilation is required.
