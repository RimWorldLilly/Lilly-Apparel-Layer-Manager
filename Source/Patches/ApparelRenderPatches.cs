using HarmonyLib;
using Lilly.ApparelLayerManager.Runtime;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    [HarmonyPatch(typeof(PawnRenderNodeWorker_Apparel_Body), nameof(PawnRenderNodeWorker_Apparel_Body.CanDrawNow))]
    internal static class ApparelBodyCoveragePatch
    {
        private static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
        {
            if (__result && node is PawnRenderNode_Apparel apparelNode
                && ApparelLayerRenderUtility.ShouldSuppress(apparelNode))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(PawnRenderNodeWorker_Apparel_Head), nameof(PawnRenderNodeWorker_Apparel_Head.CanDrawNow))]
    internal static class ApparelHeadCoveragePatch
    {
        private static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
        {
            if (__result && node is PawnRenderNode_Apparel apparelNode
                && ApparelLayerRenderUtility.ShouldSuppress(apparelNode))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(PawnRenderNodeWorker), nameof(PawnRenderNodeWorker.LayerFor))]
    internal static class ApparelBehindLayerPatch
    {
        private static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref float __result)
        {
            // The node is already parented to the head or body apparel anchor. Moving its
            // render layer backward preserves that anchor's independent center/transform.
            if (node is PawnRenderNode_Apparel apparelNode
                && ApparelLayerRenderUtility.IsBehind(apparelNode.apparel))
            {
                __result = -9.5f;
            }
        }
    }
}
