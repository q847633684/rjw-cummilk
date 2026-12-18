RDF Clothes overlay cleanup patch
Date: 2026-09-13

Purpose:
- Removes the unwanted extra black chest piece on RDF Latex Bra by neutralizing
  the SizedApparel Breasts_* and Nipples_* overlay set.
- Removes unintended genital/crotch overlays from RDF Underwear, RDF Hotpants,
  RDF Leggings, and RDF LatexPants by replacing those overlay PNGs with
  transparent files.

Included apparel folders:
  RDF_LatexBra
  RDF_Underwear
  RDF_Hotpants
  RDF_Leggings
  RDF_LatexPants

Dollsuit is intentionally NOT touched.
The patch contains only replacement PNGs + this README.
Copy the included RDF_Clothes folder over your installed RDF_Clothes folder
and choose Replace.
