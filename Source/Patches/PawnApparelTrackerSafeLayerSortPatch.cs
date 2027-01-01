using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Keeps vanilla apparel sorting safe when a saved apparel Def contains an
    /// unresolved final ApparelLayerDef cross-reference. Valid lists still use
    /// the original vanilla method unchanged.
    /// </summary>
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "SortWornApparelIntoDrawOrder")]
    [HarmonyPriority(Priority.First)]
    internal static class PawnApparelTrackerSafeLayerSortPatch
    {
        private const int InvalidLayerReferenceWarningId = 194073201;

        [HarmonyPrefix]
        private static bool Prefix(Pawn_ApparelTracker __instance)
        {
            List<Apparel> wornApparel = __instance?.WornApparel;
            if (wornApparel == null || wornApparel.Count < 2)
                return true;

            bool requiresSafeSort = false;
            for (int i = 0; i < wornApparel.Count; i++)
            {
                Apparel apparel = wornApparel[i];
                if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                {
                    requiresSafeSort = true;
                    break;
                }

                List<ApparelLayerDef> layers = apparel.def.apparel.layers;
                if (layers == null || (layers.Count > 0 && layers[layers.Count - 1] == null))
                {
                    requiresSafeSort = true;
                    break;
                }
            }

            // Preserve the full vanilla/Harmony pipeline whenever its LastLayer
            // comparison is safe. Only take over the sort for malformed references.
            if (!requiresSafeSort)
                return true;

            int removedNullApparel = wornApparel.RemoveAll(apparel => apparel == null);
            List<Apparel> sorted = wornApparel
                .OrderBy(GetEffectiveDrawOrder)
                .ToList();

            if (!wornApparel.SequenceEqual(sorted))
            {
                wornApparel.Clear();
                wornApparel.AddRange(sorted);
            }

            Log.WarningOnce(
                "[Lilly Apparel Layer Manager] Unresolved apparel or ApparelLayerDef references "
                + "were found during worn-apparel sorting. The Manager used the last valid layer "
                + "for ordering, fell back to Belt when no valid layer remained, and removed "
                + removedNullApparel + " null apparel list entr" + (removedNullApparel == 1 ? "y." : "ies."),
                InvalidLayerReferenceWarningId);

            // Harmony postfixes from other mods still run, including custom draw-order
            // rules. The vanilla comparer is skipped because it dereferences LastLayer.
            return false;
        }

        private static int GetEffectiveDrawOrder(Apparel apparel)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return GetFallbackDrawOrder();

            ApparelLayerDef lastValidLayer =
                ApparelLayerReferenceUtility.FindLastNonNull(apparel.def.apparel.layers);
            return lastValidLayer != null
                ? lastValidLayer.drawOrder
                : GetFallbackDrawOrder();
        }

        private static int GetFallbackDrawOrder()
        {
            ApparelLayerDef beltLayer = ApparelLayerDefOf.Belt;
            return beltLayer != null ? beltLayer.drawOrder : 0;
        }
    }
}