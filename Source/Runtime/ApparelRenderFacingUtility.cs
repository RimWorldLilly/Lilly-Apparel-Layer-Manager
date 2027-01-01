using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Resolves the facing used by the render worker's LayerFor implementation.
    /// Behind, visibility, and explicit Render Order must use the same effective facing.
    /// </summary>
    internal static class ApparelRenderFacingUtility
    {
        public static Rot4 Resolve(
            PawnRenderNodeWorker worker,
            PawnRenderNode node,
            PawnDrawParms parms)
        {
            if (!parms.flipHead)
                return parms.facing;

            bool workerUsesOppositeFacing =
                worker is PawnRenderNodeWorker_FlipWhenCrawling;

            if (!workerUsesOppositeFacing
                && worker is PawnRenderNodeWorker_Apparel_Body
                && node != null
                && node.Props != null
                && node.Props.oppositeFacingLayerWhenFlipped)
            {
                workerUsesOppositeFacing = true;
            }

            int effectiveFacingIndex = ApparelRenderRuleResolver.ResolveLayerFacingIndex(
                parms.facing.AsInt,
                parms.flipHead,
                workerUsesOppositeFacing);

            return effectiveFacingIndex == parms.facing.AsInt
                ? parms.facing
                : parms.facing.Opposite;
        }
    }
}