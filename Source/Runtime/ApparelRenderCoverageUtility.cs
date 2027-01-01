using System;
using System.Collections.Generic;
using System.Threading;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Resolves apparel coverage and Behind settings from immutable snapshots.
    /// This keeps the render path read-only while Mod Options edits settings.
    /// </summary>
    public static class ApparelRenderCoverageUtility
    {
        private sealed class RenderRuleSnapshot
        {
            public readonly bool TreatMissingExtensionAsCoveringAllAreas;
            public readonly Dictionary<string, ApparelRenderArea[]> LayerAreas;
            public readonly Dictionary<string, bool> LayerBehind;

            public RenderRuleSnapshot(
                bool treatMissingExtensionAsCoveringAllAreas,
                Dictionary<string, ApparelRenderArea[]> layerAreas,
                Dictionary<string, bool> layerBehind)
            {
                TreatMissingExtensionAsCoveringAllAreas = treatMissingExtensionAsCoveringAllAreas;
                LayerAreas = layerAreas;
                LayerBehind = layerBehind;
            }
        }

        private static readonly ApparelRenderArea[] BodyAreas =
        {
            ApparelRenderArea.TorsoUpper,
            ApparelRenderArea.TorsoLower,
            ApparelRenderArea.ChestAccessory,
            ApparelRenderArea.WaistAccessory,
            ApparelRenderArea.BackAccessory
        };

        private static readonly ApparelRenderArea[] HeadAreas =
        {
            ApparelRenderArea.Eyes,
            ApparelRenderArea.Ears,
            ApparelRenderArea.HeadTop
        };

        private static RenderRuleSnapshot currentSnapshot = CreateEmptySnapshot();
        private static int renderRulesRevision;

        internal static int RenderRulesRevision => Volatile.Read(ref renderRulesRevision);

        /// <summary>
        /// Rebuilds the immutable lookup snapshot after Def/settings initialization.
        /// </summary>
        internal static void RefreshSnapshot(ApparelLayerManagerSettings settings)
        {
            Dictionary<string, ApparelRenderArea[]> layerAreas =
                new Dictionary<string, ApparelRenderArea[]>(StringComparer.Ordinal);
            Dictionary<string, bool> layerBehind =
                new Dictionary<string, bool>(StringComparer.Ordinal);

            Dictionary<string, ApparelLayerRenderDefault> savedDefaults =
                new Dictionary<string, ApparelLayerRenderDefault>(StringComparer.Ordinal);
            if (settings != null && settings.LayerRenderDefaults != null)
            {
                for (int i = 0; i < settings.LayerRenderDefaults.Count; i++)
                {
                    ApparelLayerRenderDefault entry = settings.LayerRenderDefaults[i];
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.DefName))
                        savedDefaults[entry.DefName] = entry;
                }
            }

            List<ApparelLayerDef> loadedLayers = DefDatabase<ApparelLayerDef>.AllDefsListForReading;
            for (int i = 0; i < loadedLayers.Count; i++)
            {
                ApparelLayerDef layer = loadedLayers[i];
                if (layer == null || string.IsNullOrWhiteSpace(layer.defName))
                    continue;

                ApparelLayerRenderDefault saved;
                bool hasSaved = savedDefaults.TryGetValue(layer.defName, out saved);
                ApparelLayerRenderDefaultsExtension modDefaults =
                    layer.GetModExtension<ApparelLayerRenderDefaultsExtension>();

                ApparelRenderArea[] resolvedAreas;
                bool resolvedBehind;
                bool hasResolved = ApparelLayerDefaultSourceResolver.TryResolve(
                    hasSaved && saved.IsUserOverride,
                    hasSaved ? saved.Areas : null,
                    hasSaved && saved.Behind,
                    modDefaults != null,
                    modDefaults != null ? modDefaults.areas : null,
                    modDefaults != null && modDefaults.Behind,
                    hasSaved && !saved.IsUserOverride,
                    hasSaved ? saved.Areas : null,
                    hasSaved && saved.Behind,
                    out resolvedAreas,
                    out resolvedBehind);

                if (!hasResolved)
                    continue;

                layerAreas[layer.defName] = resolvedAreas;
                layerBehind[layer.defName] = resolvedBehind;
            }

            RenderRuleSnapshot next = new RenderRuleSnapshot(
                settings != null && settings.TreatApparelWithoutExtensionAsCoveringAllAreas,
                layerAreas,
                layerBehind);
            Volatile.Write(ref currentSnapshot, next);
        }

        /// <summary>
        /// Applies a ThingDef extension first, then the final ApparelLayerDef fallback.
        /// </summary>
        public static bool IsBehind(Apparel apparel)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return false;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            if (extension != null)
                return extension.Behind;

            List<ApparelLayerDef> layers = apparel.def.apparel.layers;
            ApparelLayerDef lastLayer = layers != null && layers.Count > 0
                ? layers[layers.Count - 1]
                : null;
            RenderRuleSnapshot snapshot = Volatile.Read(ref currentSnapshot);
            bool behind;
            return lastLayer != null && snapshot != null
                && snapshot.LayerBehind.TryGetValue(lastLayer.defName, out behind)
                && behind;
        }

        /// <summary>
        /// Resolves the semantic coverage set for one apparel in its existing render center.
        /// A ThingDef extension is authoritative, even when its areas list is empty.
        /// </summary>
        internal static HashSet<ApparelRenderArea> GetCoverageAreas(
            Apparel apparel,
            bool headRenderCenter)
        {
            HashSet<ApparelRenderArea> result = new HashSet<ApparelRenderArea>();
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return result;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            if (extension != null)
            {
                AddValidAreas(result, extension.areas, headRenderCenter);
                return result;
            }

            RenderRuleSnapshot snapshot = Volatile.Read(ref currentSnapshot);
            if (snapshot == null)
                return result;

            if (snapshot.TreatMissingExtensionAsCoveringAllAreas)
            {
                ApparelRenderArea[] allAreas = headRenderCenter ? HeadAreas : BodyAreas;
                for (int i = 0; i < allAreas.Length; i++)
                    result.Add(allAreas[i]);
                return result;
            }

            List<ApparelLayerDef> layers = apparel.def.apparel.layers;
            if (layers == null)
                return result;

            for (int i = 0; i < layers.Count; i++)
            {
                ApparelLayerDef layer = layers[i];
                if (layer == null)
                    continue;

                ApparelRenderArea[] layerAreas;
                if (snapshot.LayerAreas.TryGetValue(layer.defName, out layerAreas))
                    AddValidAreas(result, layerAreas, headRenderCenter);
            }

            return result;
        }

        /// <summary>
        /// Settings changes rebuild the snapshot and invalidate only render graphics.
        /// This deliberately avoids apparel gameplay notifications and stat recalculation.
        /// </summary>
        internal static void NotifyRenderingRulesChanged(bool refreshPawnCaches = true)
        {
            ApparelLayerManagerMod mod = ApparelLayerManagerMod.Instance;
            RefreshSnapshot(mod != null ? mod.Settings : null);
            Interlocked.Increment(ref renderRulesRevision);

            if (!refreshPawnCaches
                || Current.ProgramState != ProgramState.Playing
                || Current.Game == null)
            {
                return;
            }

            int eligible = 0;
            int refreshed = 0;
            int failed = 0;
            List<Pawn> pawns = new List<Pawn>(PawnsFinder.AllMapsWorldAndTemporary_Alive);
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null || pawn.Drawer == null || pawn.Drawer.renderer == null)
                    continue;

                eligible++;
                try
                {
                    pawn.Drawer.renderer.SetAllGraphicsDirty();
                    refreshed++;
                }
                catch (Exception ex)
                {
                    failed++;
                    Log.WarningOnce(
                        "[Lilly Apparel Layer Manager] Failed to invalidate a pawn render cache after "
                        + "render-rule settings changed: " + ex,
                        184731932);
                }
            }

            Log.Message("[Lilly Apparel Layer Manager][Trace] RenderRuleRefresh: eligiblePawns="
                + eligible + "; refreshed=" + refreshed + "; failed=" + failed
                + "; action=SetAllGraphicsDirty.");
        }

        private static ApparelLayerDef GetLastLayer(Apparel apparel)
        {
            List<ApparelLayerDef> layers = apparel.def.apparel.layers;
            if (layers == null || layers.Count == 0)
                return null;

            return layers[layers.Count - 1];
        }

        private static void AddValidAreas(
            HashSet<ApparelRenderArea> destination,
            IList<ApparelRenderArea> areas,
            bool headRenderCenter)
        {
            if (areas == null)
                return;

            for (int i = 0; i < areas.Count; i++)
            {
                ApparelRenderArea area = areas[i];
                if (ApparelRenderAreaSetUtility.IsAreaForRenderCenter(area, headRenderCenter))
                    destination.Add(area);
            }
        }

        private static RenderRuleSnapshot CreateEmptySnapshot()
        {
            return new RenderRuleSnapshot(
                false,
                new Dictionary<string, ApparelRenderArea[]>(StringComparer.Ordinal),
                new Dictionary<string, bool>(StringComparer.Ordinal));
        }
    }
}