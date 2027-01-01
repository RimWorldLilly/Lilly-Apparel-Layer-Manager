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

        private static bool Prefix(
            PawnRenderNodeWorker __instance,
            PawnRenderNode node,
            PawnDrawParms parms,
            ref float __result)
        {
            PawnRenderNode_Apparel apparelNode = node as PawnRenderNode_Apparel;
            if (apparelNode == null || apparelNode.apparel == null)
                return true;

            try
            {
                Rot4 orderFacing = FacingUsedByLayerFor(__instance, node, parms);

                int renderOrder;
                if (!ApparelRenderCoverageUtility.TryGetRenderOrder(
                    apparelNode.apparel, orderFacing, out renderOrder))
                {
                    return true;
                }

                // Match vanilla AltitudeFor: preserve the worker's virtual LayerFor
                // implementation (including directional DrawData and flip handling),
                // then run each registered TransformLayer subworker exactly once.
                float layer = __instance.LayerFor(node, parms);
                if (node.Props != null)
                {
                    foreach (PawnRenderSubWorker subWorker in node.Props.SubWorkers)
                        subWorker.TransformLayer(node, parms, ref layer);
                }

                __result = PawnRenderUtility.AltitudeForLayer(layer);
                return false;
            }
            catch (Exception ex)
            {
                Log.WarningOnce(
                    "[Lilly Apparel Layer Manager] Custom directional apparel render order failed. "
                    + "Vanilla AltitudeFor was allowed to run.\n" + ex,
                    MissingCenterWarningId + 2);
                return true;
            }
        }

        private static void Postfix(
            PawnRenderNodeWorker __instance,
            PawnRenderNode node,
            PawnDrawParms parms,
            ref float __result)
        {
            try
            {
                PawnRenderNode_Apparel apparelNode = node as PawnRenderNode_Apparel;
                if (apparelNode == null || apparelNode.apparel == null)
                    return;

                Rot4 behindFacing = FacingUsedByLayerFor(__instance, node, parms);
                if (!ApparelRenderCoverageUtility.IsBehind(apparelNode.apparel, behindFacing))
                    return;

                PawnRenderNodeTagDef centerTag;
                PawnRenderNodeTagDef parentTag = node.Props != null ? node.Props.parentTagDef : null;
                if (parentTag == PawnRenderNodeTagDefOf.ApparelHead
                    || (parentTag == null && __instance is PawnRenderNodeWorker_Apparel_Head))
                    centerTag = PawnRenderNodeTagDefOf.Head;
                else if (parentTag == PawnRenderNodeTagDefOf.ApparelBody
                    || (parentTag == null && __instance is PawnRenderNodeWorker_Apparel_Body))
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

        private static Rot4 FacingUsedByLayerFor(
            PawnRenderNodeWorker worker,
            PawnRenderNode node,
            PawnDrawParms parms)
        {
            if (!parms.flipHead)
                return parms.facing;

            bool workerUsesOppositeFacing =
                worker is PawnRenderNodeWorker_FlipWhenCrawling;

            // Body apparel only flips its layer-facing when this property is enabled.
            if (!workerUsesOppositeFacing
                && worker is PawnRenderNodeWorker_Apparel_Body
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
