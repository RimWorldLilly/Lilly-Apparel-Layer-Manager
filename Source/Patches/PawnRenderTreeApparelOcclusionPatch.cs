using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Filters only fully occluded apparel draw requests after vanilla has built and
    /// transformed the request list. Children and unrelated render nodes are retained.
    /// </summary>
    [HarmonyPatch(typeof(PawnRenderTree), nameof(PawnRenderTree.ParallelPreDraw))]
    internal static class PawnRenderTreeApparelOcclusionPatch
    {
        private const int MissingRequestsFieldWarningId = 184731933;
        private const int OcclusionFailureErrorId = 184731934;
        private const int RequestRestoreWarningId = 184731935;

        private static readonly System.Reflection.FieldInfo DrawRequestsField =
            AccessTools.Field(typeof(PawnRenderTree), "drawRequests");

        private static readonly ConditionalWeakTable<PawnRenderTree, RenderTreeCache> Caches =
            new ConditionalWeakTable<PawnRenderTree, RenderTreeCache>();

        private sealed class RenderTreeCache
        {
            public bool Initialized;
            public int Revision;
            public bool DrawOrderSnapshotValid = true;
            public bool HasUnfilteredBackup;
            public bool RestoreFailedThisCall;
            public readonly List<PawnGraphicDrawRequest> UnfilteredRequests =
                new List<PawnGraphicDrawRequest>();
            public readonly List<PawnRenderNode> UnfilteredRequestNodes =
                new List<PawnRenderNode>();
            public readonly List<PawnRenderNode> FilteredRequestNodes =
                new List<PawnRenderNode>();
            public readonly List<PawnRenderNode> ApparelNodes =
                new List<PawnRenderNode>();
            public readonly List<int> ApparelDrawOrders =
                new List<int>();
            public readonly HashSet<Apparel> SuppressedApparel =
                new HashSet<Apparel>();
        }

        private enum RenderCenter
        {
            Body,
            Head
        }

        private sealed class ApparelEntry
        {
            public Apparel Apparel;
            public RenderCenter Center;
            public int DrawOrder;
            public bool Behind;
            public HashSet<ApparelRenderArea> Areas;
        }

        private static void Prefix(PawnRenderTree __instance)
        {
            if (__instance == null || DrawRequestsField == null)
                return;

            List<PawnGraphicDrawRequest> requests =
                DrawRequestsField.GetValue(__instance) as List<PawnGraphicDrawRequest>;
            if (requests == null || !Caches.TryGetValue(__instance, out RenderTreeCache cache))
                return;

            lock (cache)
            {
                cache.RestoreFailedThisCall = false;
                if (!cache.HasUnfilteredBackup)
                    return;

                // Another patch may have modified the list after our previous postfix.
                // Never overwrite a request list that no longer matches our own filtered output.
                if (!RequestNodesMatch(requests, cache.FilteredRequestNodes))
                {
                    // A later patch modified our filtered list. Restore the original vanilla
                    // requests and skip filtering once; the following frame starts from a clean
                    // request cache instead of permanently losing previously suppressed apparel.
                    requests.Clear();
                    requests.AddRange(cache.UnfilteredRequests);
                    cache.HasUnfilteredBackup = false;
                    cache.UnfilteredRequests.Clear();
                    cache.SuppressedApparel.Clear();
                    cache.Initialized = false;
                    CaptureRequestNodes(requests, cache.FilteredRequestNodes);
                    cache.RestoreFailedThisCall = true;
                    Log.WarningOnce(
                        "[Lilly Apparel Layer Manager] PawnRenderTree.drawRequests changed after "
                        + "apparel filtering. The Manager restored its unfiltered request snapshot "
                        + "and skipped occlusion for this render call.",
                        RequestRestoreWarningId);
                    return;
                }

                // Restore the complete vanilla request list before vanilla applies transforms.
                // ParallelPreDraw recalculates matrices for every restored request below.
                requests.Clear();
                requests.AddRange(cache.UnfilteredRequests);
            }
        }

        private static void Postfix(PawnRenderTree __instance)
        {
            if (__instance == null)
                return;

            RenderTreeCache cache = null;
            List<PawnGraphicDrawRequest> requests = null;
            try
            {
                if (DrawRequestsField == null)
                {
                    Log.WarningOnce(
                        "[Lilly Apparel Layer Manager] PawnRenderTree.drawRequests was not found. "
                        + "Apparel area occlusion was disabled; vanilla drawing was preserved.",
                        MissingRequestsFieldWarningId);
                    return;
                }

                requests = DrawRequestsField.GetValue(__instance) as List<PawnGraphicDrawRequest>;
                if (requests == null)
                    return;

                cache = Caches.GetValue(
                    __instance,
                    delegate(PawnRenderTree ignored) { return new RenderTreeCache(); });

                lock (cache)
                {
                    if (cache.RestoreFailedThisCall)
                    {
                        cache.RestoreFailedThisCall = false;
                        return;
                    }

                    int revision = ApparelRenderCoverageUtility.RenderRulesRevision;
                    if (cache.Initialized
                        && cache.Revision == revision
                        && cache.DrawOrderSnapshotValid
                        && RequestsMatchCachedApparelNodes(
                            requests,
                            cache.ApparelNodes,
                            cache.ApparelDrawOrders)
                        && RequestNodesMatch(requests, cache.UnfilteredRequestNodes))
                    {
                        ApplySuppression(requests, cache.SuppressedApparel);
                        CaptureRequestNodes(requests, cache.FilteredRequestNodes);
                        return;
                    }

                    // The Prefix restored all previously suppressed requests. If vanilla
                    // rebuilt the tree this is also the complete new request list.
                    List<PawnRenderNode_Apparel> currentNodes = CollectApparelNodes(requests);
                    List<ApparelEntry> entries = BuildEntries(currentNodes);
                    HashSet<Apparel> suppressed = FindSuppressedApparel(entries);

                    cache.UnfilteredRequestNodes.Clear();
                    CaptureRequestNodes(requests, cache.UnfilteredRequestNodes);
                    cache.ApparelNodes.Clear();
                    cache.ApparelDrawOrders.Clear();
                    cache.DrawOrderSnapshotValid = true;
                    for (int i = 0; i < currentNodes.Count; i++)
                    {
                        PawnRenderNode_Apparel node = currentNodes[i];
                        cache.ApparelNodes.Add(node);
                        int drawOrder;
                        if (TryGetLastLayerDrawOrder(node, out drawOrder))
                        {
                            cache.ApparelDrawOrders.Add(drawOrder);
                        }
                        else
                        {
                            cache.ApparelDrawOrders.Add(0);
                            cache.DrawOrderSnapshotValid = false;
                        }
                    }

                    cache.SuppressedApparel.Clear();
                    foreach (Apparel apparel in suppressed)
                        cache.SuppressedApparel.Add(apparel);

                    cache.UnfilteredRequests.Clear();
                    cache.HasUnfilteredBackup = suppressed.Count > 0;
                    if (cache.HasUnfilteredBackup)
                        cache.UnfilteredRequests.AddRange(requests);

                    cache.Revision = revision;
                    cache.Initialized = true;

                    ApplySuppression(requests, cache.SuppressedApparel);
                    CaptureRequestNodes(requests, cache.FilteredRequestNodes);
                }
            }
            catch (Exception ex)
            {
                // Restore the unfiltered list on failure so one bad apparel cannot leave
                // the render tree permanently missing requests.
                if (cache != null && requests != null)
                {
                    lock (cache)
                    {
                        if (cache.HasUnfilteredBackup && cache.UnfilteredRequests.Count > 0)
                        {
                            requests.Clear();
                            requests.AddRange(cache.UnfilteredRequests);
                        }
                        cache.HasUnfilteredBackup = false;
                        cache.Initialized = false;
                        cache.SuppressedApparel.Clear();
                    }
                }

                Log.ErrorOnce(
                    "[Lilly Apparel Layer Manager] Apparel coverage filtering failed. "
                    + "The original vanilla draw-request path was restored where possible.\n"
                    + ex,
                    OcclusionFailureErrorId);
            }
        }

        private static void ApplySuppression(
            List<PawnGraphicDrawRequest> requests,
            HashSet<Apparel> suppressed)
        {
            if (suppressed == null || suppressed.Count == 0)
                return;

            for (int i = requests.Count - 1; i >= 0; i--)
            {
                PawnRenderNode_Apparel apparelNode =
                    requests[i].node as PawnRenderNode_Apparel;
                if (apparelNode != null
                    && apparelNode.apparel != null
                    && suppressed.Contains(apparelNode.apparel))
                {
                    // Remove only this apparel node's own draw request.
                    // Requests belonging to its child nodes remain intact.
                    requests.RemoveAt(i);
                }
            }
        }

        private static void CaptureRequestNodes(
            List<PawnGraphicDrawRequest> requests,
            List<PawnRenderNode> target)
        {
            target.Clear();
            for (int i = 0; i < requests.Count; i++)
                target.Add(requests[i].node);
        }

        private static bool RequestNodesMatch(
            List<PawnGraphicDrawRequest> requests,
            List<PawnRenderNode> snapshot)
        {
            if (requests == null || requests.Count != snapshot.Count)
                return false;

            for (int i = 0; i < requests.Count; i++)
            {
                if (!ReferenceEquals(requests[i].node, snapshot[i]))
                    return false;
            }

            return true;
        }

        private static List<PawnRenderNode_Apparel> CollectApparelNodes(
            List<PawnGraphicDrawRequest> requests)
        {
            List<PawnRenderNode_Apparel> result =
                new List<PawnRenderNode_Apparel>();
            for (int i = 0; i < requests.Count; i++)
            {
                PawnRenderNode_Apparel apparelNode =
                    requests[i].node as PawnRenderNode_Apparel;
                if (apparelNode == null || apparelNode.apparel == null)
                    continue;

                result.Add(apparelNode);
            }

            return result;
        }

        private static bool RequestsMatchCachedApparelNodes(
            List<PawnGraphicDrawRequest> requests,
            List<PawnRenderNode> cachedNodes,
            List<int> cachedDrawOrders)
        {
            if (cachedNodes.Count != cachedDrawOrders.Count)
                return false;

            int cachedIndex = 0;
            for (int i = 0; i < requests.Count; i++)
            {
                PawnRenderNode_Apparel apparelNode =
                    requests[i].node as PawnRenderNode_Apparel;
                if (apparelNode == null || apparelNode.apparel == null)
                    continue;

                if (cachedIndex >= cachedNodes.Count
                    || !ReferenceEquals(cachedNodes[cachedIndex], apparelNode))
                {
                    return false;
                }

                int currentDrawOrder;
                if (!TryGetLastLayerDrawOrder(apparelNode, out currentDrawOrder)
                    || cachedDrawOrders[cachedIndex] != currentDrawOrder)
                {
                    return false;
                }

                cachedIndex++;
            }

            return cachedIndex == cachedNodes.Count;
        }

        private static bool TryGetLastLayerDrawOrder(
            PawnRenderNode_Apparel node,
            out int drawOrder)
        {
            drawOrder = 0;
            if (node == null || node.apparel == null
                || node.apparel.def == null || node.apparel.def.apparel == null)
                return false;

            List<ApparelLayerDef> layers = node.apparel.def.apparel.layers;
            if (layers == null || layers.Count == 0)
                return false;

            ApparelLayerDef lastLayer = layers[layers.Count - 1];
            if (lastLayer == null)
                return false;

            drawOrder = lastLayer.drawOrder;
            return true;
        }

        private static List<ApparelEntry> BuildEntries(
            List<PawnRenderNode_Apparel> nodes)
        {
            List<ApparelEntry> entries = new List<ApparelEntry>();
            HashSet<Apparel> seenApparel = new HashSet<Apparel>();

            for (int i = 0; i < nodes.Count; i++)
            {
                PawnRenderNode_Apparel node = nodes[i];
                Apparel apparel = node.apparel;
                if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                    continue;
                if (!seenApparel.Add(apparel))
                    continue;

                PawnRenderNodeTagDef parentTag =
                    node.Props != null ? node.Props.parentTagDef : null;

                RenderCenter center;
                bool headRenderCenter;
                if (parentTag == PawnRenderNodeTagDefOf.ApparelHead)
                {
                    center = RenderCenter.Head;
                    headRenderCenter = true;
                }
                else if (parentTag == PawnRenderNodeTagDefOf.ApparelBody)
                {
                    center = RenderCenter.Body;
                    headRenderCenter = false;
                }
                else
                {
                    continue;
                }

                List<ApparelLayerDef> layers = apparel.def.apparel.layers;
                if (layers == null || layers.Count == 0)
                    continue;

                ApparelLayerDef lastLayer = layers[layers.Count - 1];
                if (lastLayer == null)
                    continue;

                HashSet<ApparelRenderArea> areas =
                    ApparelRenderCoverageUtility.GetCoverageAreas(apparel, headRenderCenter);

                entries.Add(new ApparelEntry
                {
                    Apparel = apparel,
                    Center = center,
                    DrawOrder = lastLayer.drawOrder,
                    Behind = ApparelRenderCoverageUtility.IsBehind(apparel),
                    Areas = areas
                });
            }

            return entries;
        }

        private static HashSet<Apparel> FindSuppressedApparel(List<ApparelEntry> entries)
        {
            HashSet<Apparel> suppressed = new HashSet<Apparel>();

            for (int sourceIndex = 0; sourceIndex < entries.Count; sourceIndex++)
            {
                ApparelEntry source = entries[sourceIndex];
                if (source.Behind || source.Areas == null || source.Areas.Count == 0)
                    continue;

                for (int targetIndex = 0; targetIndex < entries.Count; targetIndex++)
                {
                    if (sourceIndex == targetIndex)
                        continue;

                    ApparelEntry target = entries[targetIndex];
                    if (ReferenceEquals(source.Apparel, target.Apparel))
                        continue;
                    if (source.Center != target.Center)
                        continue;
                    if (source.DrawOrder <= target.DrawOrder)
                        continue;
                    if (target.Areas == null || target.Areas.Count == 0)
                        continue;

                    if (CoversEveryArea(source.Areas, target.Areas))
                        suppressed.Add(target.Apparel);
                }
            }

            return suppressed;
        }

        private static bool CoversEveryArea(
            HashSet<ApparelRenderArea> coveringAreas,
            HashSet<ApparelRenderArea> coveredAreas)
        {
            if (coveringAreas == null || coveredAreas == null
                || coveringAreas.Count == 0 || coveredAreas.Count == 0)
            {
                return false;
            }

            foreach (ApparelRenderArea area in coveredAreas)
            {
                if (!coveringAreas.Contains(area))
                    return false;
            }

            return true;
        }
    }
}