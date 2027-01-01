using System;
using HarmonyLib;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Applies direction-specific apparel visibility before its render request and children
    /// are appended to the pawn render tree.
    /// </summary>
    [HarmonyPatch(typeof(PawnRenderNodeWorker), nameof(PawnRenderNodeWorker.CanDrawNow))]
    internal static class PawnRenderNodeWorkerApparelVisibilityPatch
    {
        private const int VisibilityFailureWarningId = 184731936;

        private static void Postfix(
            PawnRenderNode node,
            PawnDrawParms parms,
            ref bool __result)
        {
            if (!__result)
                return;

            PawnRenderNode_Apparel apparelNode = node as PawnRenderNode_Apparel;
            if (apparelNode == null || apparelNode.apparel == null)
                return;

            try
            {
                if (!ApparelRenderCoverageUtility.IsVisibleInRotation(
                    apparelNode.apparel, parms.facing))
                {
                    // CanDrawNow is checked before children are appended, so a hidden apparel
                    // also suppresses render-node children belonging to that apparel.
                    __result = false;
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce(
                    "[Lilly Apparel Layer Manager] Direction-specific apparel visibility failed. "
                    + "Vanilla visibility was preserved.\n" + ex,
                    VisibilityFailureWarningId);
            }
        }
    }
}
