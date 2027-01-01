namespace Lilly.ApparelLayerManager
{
    internal enum ApparelRenderCenter
    {
        Body,
        Head
    }

    /// <summary>
    /// Shared render-node classification and semantic-area suppression rules.
    /// These methods are intentionally independent of RimWorld types so CI can
    /// exercise the decisions without loading game assemblies.
    /// </summary>
    internal static class ApparelRenderOcclusionResolver
    {
        public static bool TryResolveRenderCenter(
            bool parentTagIsHead,
            bool parentTagIsBody,
            bool workerIsHead,
            bool workerIsBody,
            out ApparelRenderCenter center)
        {
            // Explicit render-tree metadata takes precedence over worker inference.
            if (parentTagIsHead)
            {
                center = ApparelRenderCenter.Head;
                return true;
            }

            if (parentTagIsBody)
            {
                center = ApparelRenderCenter.Body;
                return true;
            }

            // Some custom render nodes omit parentTagDef. Use the worker type only
            // as a fallback; never guess a center for an unknown worker.
            if (workerIsHead)
            {
                center = ApparelRenderCenter.Head;
                return true;
            }

            if (workerIsBody)
            {
                center = ApparelRenderCenter.Body;
                return true;
            }

            center = ApparelRenderCenter.Body;
            return false;
        }

        public static bool ShouldSuppress(
            float sourceDepth,
            bool sourceBehind,
            ApparelRenderCenter sourceCenter,
            System.Collections.Generic.ICollection<ApparelRenderArea> sourceAreas,
            float targetDepth,
            ApparelRenderCenter targetCenter,
            System.Collections.Generic.ICollection<ApparelRenderArea> targetAreas)
        {
            if (sourceBehind || sourceCenter != targetCenter)
                return false;

            if (sourceDepth <= targetDepth)
                return false;

            return ApparelRenderAreaSetUtility.CoversEveryArea(
                sourceAreas, targetAreas);
        }
    }
}