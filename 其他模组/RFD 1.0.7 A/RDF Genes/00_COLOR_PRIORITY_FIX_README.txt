RDF Genes - Color Priority Fix (2026-09-11)

Purpose
-------
RDF skin and hair color genes are visually dominant whenever an RDF color gene is present.
If several RDF colors are present, one stable pseudo-random RDF variant is selected per pawn.
Inheritance/endogene/xenogene behavior is not changed.

Compile on Windows
------------------
1. Put the folder "RDF Genes" directly into your RimWorld\Mods folder.
2. Double-click Compile.bat.
3. SUCCESS means Modules\Genes\Base\Assemblies\RDFGenes.dll was rebuilt and replaced.
4. If compilation fails, send Compile.log from the "RDF Genes" folder to ChatGPT.

Safety
------
The old DLL is copied to:
Modules\Genes\Base\Assemblies\RDFGenes.dll.before_compile.bak
before the successfully built DLL replaces it.
