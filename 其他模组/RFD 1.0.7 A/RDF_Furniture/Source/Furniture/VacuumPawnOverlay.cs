using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    public class CompProperties_VacuumPawnOverlay : CompProperties
    {
        public CompProperties_VacuumPawnOverlay()
        {
            compClass = typeof(CompVacuumPawnOverlay);
        }
    }

    public class CompVacuumPawnOverlay : ThingComp
    {
        public override List<PawnRenderNode> CompRenderNodes()
        {
            Pawn pawn = parent as Pawn;
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
            {
                return null;
            }

            PawnRenderNodeProperties nodeProps = new PawnRenderNodeProperties();
            nodeProps.nodeClass = typeof(PawnRenderNode_VacuumFilm);
            nodeProps.workerClass = typeof(PawnRenderNodeWorker);
            nodeProps.texPath = "RDF/VacuumBeds/PawnVacuumFilm";
            nodeProps.shaderTypeDef = ShaderTypeDefOf.Transparent;
            nodeProps.baseLayer = 100f;
            nodeProps.drawSize = new Vector2(1.14f, 1.92f);
            nodeProps.overrideMeshSize = new Vector2(1f, 1f);
            nodeProps.debugLabel = "RDF V2 occupied sleeping-slot membrane";
            nodeProps.useGraphic = true;
            nodeProps.subworkerClasses = new List<Type>
            {
                typeof(PawnRenderSubWorker_VacuumFilm)
            };

            PawnRenderNode node = new PawnRenderNode_VacuumFilm(
                pawn,
                nodeProps,
                pawn.Drawer.renderer.renderTree
            );

            return new List<PawnRenderNode> { node };
        }
    }

    public class PawnRenderNode_VacuumFilm : PawnRenderNode
    {
        public PawnRenderNode_VacuumFilm(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            return GraphicDatabase.Get<Graphic_Single>(
                Props.texPath,
                Props.shaderTypeDef.Shader,
                Vector2.one,
                Color.white
            );
        }
    }

    public class PawnRenderSubWorker_VacuumFilm : PawnRenderSubWorker
    {
        private static bool Active(Pawn pawn, Building_VacuumBed bed)
        {
            // Vacuum Bed V2 no longer draws its film from the pawn render tree.
            // Building_VacuumBed explicitly renders the real sleeper and then draws
            // one mattress-aligned foreground membrane last. Keeping this legacy
            // pawn node active causes a second, pawn-centered capsule to appear far
            // above the mattress, especially with custom body graphics.
            return false;
        }

        private static Building_VacuumBed ResolveBed(Pawn pawn, Building_Bed parmsBed)
        {
            Building_VacuumBed bed = parmsBed as Building_VacuumBed;
            if (bed == null && pawn != null)
            {
                bed = pawn.CurrentBed() as Building_VacuumBed;
            }
            return bed;
        }

        public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms)
        {
            Pawn pawn = parms.pawn;
            Building_VacuumBed bed = ResolveBed(pawn, parms.bed);
            return Active(pawn, bed);
        }

        public override void TransformLayer(PawnRenderNode node, PawnDrawParms parms, ref float layer)
        {
            Pawn pawn = parms.pawn;
            Building_VacuumBed bed = ResolveBed(pawn, parms.bed);
            if (Active(pawn, bed))
            {
                // Highest pawn-render layer: taut membrane is above body, hair and apparel.
                layer = 100f;
            }
        }
    }
}
