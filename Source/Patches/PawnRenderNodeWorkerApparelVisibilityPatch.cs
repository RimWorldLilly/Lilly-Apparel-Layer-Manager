using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Applies direction-specific apparel visibility at the request traversal boundary.
    /// This also covers custom apparel workers that override CanDrawNow without calling base.
    /// </summary>
    [HarmonyPatch(typeof(PawnRenderNode), nameof(PawnRenderNode.AppendRequests))]
    internal static class PawnRenderNodeWorkerApparelVisibilityPatch
    {
        private const int VisibilityFailureWarningId = 184731936;

        private static bool Prefix(PawnRenderNode __instance, PawnDrawParms parms)
        {
            PawnRenderNode_Apparel apparelNode = __instance as PawnRenderNode_Apparel;
            if (apparelNode == null || apparelNode.apparel == null)
                return true;

            try
            {
                // Skipping AppendRequests also prevents child nodes owned by this apparel
                // from being traversed, regardless of the apparel's custom worker.
                Rot4 layerFacing = ApparelRenderFacingUtility.Resolve(
                    apparelNode.Worker, apparelNode, parms);
                return ApparelRenderCoverageUtility.IsVisibleInRotation(
                    apparelNode.apparel, layerFacing);
            }
            catch (Exception ex)
            {
                Log.WarningOnce(
                    "[Lilly Apparel Layer Manager] Direction-specific apparel visibility failed. "
                    + "Vanilla visibility was preserved.\n" + ex,
                    VisibilityFailureWarningId);
                return true;
            }
        }
    }
}
