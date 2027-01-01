using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Applies optional direction-specific apparel render-order altitude, then caps Behind
    /// apparel behind its matching head/body center.
    /// </summary>
    [HarmonyPatch(typeof(PawnRenderNodeWorker), nameof(PawnRenderNodeWorker.AltitudeFor))]
    internal static class PawnRenderNodeWorkerAltitudeForBehindPatch
    {
        private const int MissingCenterWarningId = 184731920;

        private static void Postfix(
            PawnRenderNode node,
            PawnDrawParms parms,
            ref float __result)
        {
            try
            {
                PawnRenderNode_Apparel apparelNode = node as PawnRenderNode_Apparel;
                if (apparelNode == null || apparelNode.apparel == null)
                    return;

                int renderOrder;
                if (ApparelRenderCoverageUtility.TryGetRenderOrder(
                    apparelNode.apparel, parms.facing, out renderOrder))
                {
                    // RenderOrder uses the same 0..100 layer scale as DrawData.LayerForRot.
                    // A missing setting leaves the vanilla node and DrawData result untouched.
                    float customLayer = renderOrder;
                    if (node.Props != null && node.Props.SubWorkers != null)
                    {
                        foreach (PawnRenderSubWorker subWorker in node.Props.SubWorkers)
                            subWorker.TransformLayer(node, parms, ref customLayer);
                    }
                    __result = PawnRenderUtility.AltitudeForLayer(customLayer);
                }

                if (!ApparelRenderCoverageUtility.IsBehind(apparelNode.apparel, parms.facing))
                    return;

                if (node.Props == null || node.Props.parentTagDef == null)
                    return;

                PawnRenderNodeTagDef centerTag;
                if (node.Props.parentTagDef == PawnRenderNodeTagDefOf.ApparelHead)
                    centerTag = PawnRenderNodeTagDefOf.Head;
                else if (node.Props.parentTagDef == PawnRenderNodeTagDefOf.ApparelBody)
                    centerTag = PawnRenderNodeTagDefOf.Body;
                else
                    return;

                PawnRenderNode centerNode;
                if (node.tree == null
                    || !node.tree.TryGetNodeByTag(centerTag, out centerNode)
                    || centerNode == null
                    || centerNode.Worker == null)
                {
                    Log.WarningOnce(
                        "[Lilly Apparel Layer Manager] A Behind apparel render node had no matching "
                        + "head/body center node. Its vanilla altitude was preserved.",
                        MissingCenterWarningId);
                    return;
                }

                // Keep the normal/custom order result, but cap it behind both the matching center
                // and vanilla's explicit Layer_Carried_Behind depth.
                float centerAltitude = centerNode.Worker.AltitudeFor(centerNode, parms);
                float vanillaBehindAltitude =
                    PawnRenderUtility.AltitudeForLayer(PawnRenderUtility.Layer_Carried_Behind);
                float belowCenterAltitude = centerAltitude - PawnRenderNode.SubInterval;
                float behindLimit = Math.Min(vanillaBehindAltitude, belowCenterAltitude);

                __result = Math.Min(__result, behindLimit);
            }
            catch (Exception ex)
            {
                Log.ErrorOnce(
                    "[Lilly Apparel Layer Manager] Failed to apply directional apparel render rules. "
                    + "Vanilla altitude was retained where possible.\n" + ex,
                    MissingCenterWarningId + 1);
            }
        }
    }
}
