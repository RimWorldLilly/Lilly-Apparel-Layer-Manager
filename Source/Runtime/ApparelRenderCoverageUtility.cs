using System;
using System.Collections.Generic;
using System.Threading;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Resolves apparel coverage and directional rendering rules from immutable snapshots.
    /// This keeps the render path read-only while Mod Options edits settings.
    /// </summary>
    public static class ApparelRenderCoverageUtility
    {
        private sealed class LayerRenderRule
        {
            public ApparelRenderArea[] Areas = Array.Empty<ApparelRenderArea>();
            public bool HasBehindDefault;
            public bool Behind;

            public readonly bool[] HasDirectionalBehind = new bool[4];
            public readonly bool[] DirectionalBehind = new bool[4];

            public int RenderOrder = ApparelRenderOrderUtility.Unset;
            public readonly int[] DirectionalRenderOrders =
            {
                ApparelRenderOrderUtility.Unset,
                ApparelRenderOrderUtility.Unset,
                ApparelRenderOrderUtility.Unset,
                ApparelRenderOrderUtility.Unset
            };

            public readonly bool[] HasDirectionalVisibility = new bool[4];
            public readonly bool[] DirectionalVisibility = new bool[4];
        }

        private sealed class RenderRuleSnapshot
        {
            public readonly bool TreatMissingExtensionAsCoveringAllAreas;
            public readonly Dictionary<string, LayerRenderRule> LayerRules;

            public RenderRuleSnapshot(
                bool treatMissingExtensionAsCoveringAllAreas,
                Dictionary<string, LayerRenderRule> layerRules)
            {
                TreatMissingExtensionAsCoveringAllAreas = treatMissingExtensionAsCoveringAllAreas;
                LayerRules = layerRules;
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
            Dictionary<string, LayerRenderRule> layerRules =
                new Dictionary<string, LayerRenderRule>(StringComparer.Ordinal);

            Dictionary<string, ApparelLayerRenderDefault> userOverrides =
                new Dictionary<string, ApparelLayerRenderDefault>(StringComparer.Ordinal);
            if (settings != null && settings.LayerRenderDefaults != null)
            {
                for (int i = 0; i < settings.LayerRenderDefaults.Count; i++)
                {
                    ApparelLayerRenderDefault entry = settings.LayerRenderDefaults[i];
                    if (entry != null && entry.IsUserOverride
                        && !string.IsNullOrWhiteSpace(entry.DefName))
                    {
                        userOverrides[entry.DefName] = entry;
                    }
                }
            }

            List<ApparelLayerDef> loadedLayers = DefDatabase<ApparelLayerDef>.AllDefsListForReading;
            for (int i = 0; i < loadedLayers.Count; i++)
            {
                ApparelLayerDef layer = loadedLayers[i];
                if (layer == null || string.IsNullOrWhiteSpace(layer.defName))
                    continue;

                ApparelLayerRenderDefault saved;
                bool hasUserOverride = userOverrides.TryGetValue(layer.defName, out saved);
                ApparelLayerRenderDefaultsExtension modDefaults =
                    layer.GetModExtension<ApparelLayerRenderDefaultsExtension>();

                ApparelRenderArea[] resolvedAreas;
                bool resolvedBehind;
                bool hasResolved = ApparelLayerDefaultSourceResolver.TryResolve(
                    hasUserOverride,
                    hasUserOverride ? saved.Areas : null,
                    hasUserOverride && saved.Behind,
                    modDefaults != null,
                    modDefaults != null ? modDefaults.areas : null,
                    modDefaults != null && modDefaults.Behind,
                    out resolvedAreas,
                    out resolvedBehind);

                if (!hasResolved && modDefaults == null)
                    continue;

                LayerRenderRule rule = new LayerRenderRule
                {
                    Areas = hasResolved ? resolvedAreas : Array.Empty<ApparelRenderArea>(),
                    HasBehindDefault = hasResolved,
                    Behind = hasResolved && resolvedBehind
                };

                if (modDefaults != null)
                {
                    if (modDefaults.renderOrder != ApparelRenderOrderUtility.Unset)
                        rule.RenderOrder = ApparelRenderOrderUtility.Clamp(modDefaults.renderOrder);

                    ApparelRenderDirectionSettings.CopyRenderOrders(
                        modDefaults.renderOrderByRotation,
                        rule.DirectionalRenderOrders);
                    ApparelRenderDirectionSettings.CopyVisibilityValues(
                        modDefaults.visibilityByRotation,
                        rule.HasDirectionalVisibility,
                        rule.DirectionalVisibility);
                }

                // Keep source-specific directional Behind defaults alongside the resolved
                // common value. User-provided entries override only their own directions;
                // directions the user did not configure keep the Def-provided default so
                // an empty saved behindByRotation list cannot erase the layer default.
                if (hasUserOverride)
                {
                    ApparelRenderDirectionSettings.CopyBehindValues(
                        saved.BehindByRotation,
                        rule.HasDirectionalBehind,
                        rule.DirectionalBehind);
                    if (modDefaults != null)
                    {
                        for (int rotation = 0; rotation < 4; rotation++)
                        {
                            if (rule.HasDirectionalBehind[rotation])
                                continue;
                            bool defBehind;
                            if (ApparelRenderDirectionSettings.TryGetBehind(
                                modDefaults.behindByRotation,
                                RotationFromIndex(rotation),
                                out defBehind))
                            {
                                rule.HasDirectionalBehind[rotation] = true;
                                rule.DirectionalBehind[rotation] = defBehind;
                            }
                        }
                    }
                }
                else if (modDefaults != null)
                {
                    ApparelRenderDirectionSettings.CopyBehindValues(
                        modDefaults.behindByRotation,
                        rule.HasDirectionalBehind,
                        rule.DirectionalBehind);
                }

                layerRules[layer.defName] = rule;
            }

            RenderRuleSnapshot next = new RenderRuleSnapshot(
                settings != null && settings.TreatApparelWithoutExtensionAsCoveringAllAreas,
                layerRules);
            Volatile.Write(ref currentSnapshot, next);
        }

        /// <summary>
        /// Compatibility overload. Direction-specific rules are evaluated by render patches
        /// through the facing-aware overload.
        /// </summary>
        public static bool IsBehind(Apparel apparel)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return false;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            if (extension != null)
                return extension.Behind;

            LayerRenderRule layerRule =
                GetLastLayerRule(apparel, Volatile.Read(ref currentSnapshot));
            return layerRule != null && layerRule.HasBehindDefault && layerRule.Behind;
        }

        /// <summary>
        /// Resolves Behind for the current facing. ThingDef directional values take priority,
        /// followed by the layer default and its directional values.
        /// </summary>
        public static bool IsBehind(Apparel apparel, Rot4 facing)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return false;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            LayerRenderRule layerRule = GetLastLayerRule(apparel, Volatile.Read(ref currentSnapshot));

            bool thingDirectionalBehind = false;
            bool hasThingDirectionalBehind = extension != null
                && ApparelRenderDirectionSettings.TryGetBehind(
                    extension.behindByRotation, facing, out thingDirectionalBehind);
            if (extension == null)
                thingDirectionalBehind = false;

            bool layerDirectionalBehind = false;
            bool hasLayerDirectionalBehind = layerRule != null
                && ApparelRenderDirectionSettings.TryGetDirectionValue(
                    layerRule.HasDirectionalBehind,
                    layerRule.DirectionalBehind,
                    facing,
                    out layerDirectionalBehind);
            if (layerRule == null)
                layerDirectionalBehind = false;

            return ApparelRenderRuleResolver.ResolveBehind(
                extension != null,
                hasThingDirectionalBehind,
                thingDirectionalBehind,
                extension != null && extension.inheritLayerBehindDefaultsForMissingRotations,
                extension != null && extension.Behind,
                hasLayerDirectionalBehind,
                layerDirectionalBehind,
                layerRule != null && layerRule.HasBehindDefault,
                layerRule != null && layerRule.Behind);
        }

        /// <summary>
        /// Resolves the absolute vanilla render-layer index for the apparel and facing.
        /// Higher values render in front. Returns false when vanilla ordering should be kept.
        /// </summary>
        public static bool TryGetRenderOrder(
            Apparel apparel,
            Rot4 facing,
            out int renderOrder)
        {
            renderOrder = ApparelRenderOrderUtility.Unset;
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return false;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            int thingDirectional = ApparelRenderOrderUtility.Unset;
            int thingCommon = extension != null
                ? extension.renderOrder
                : ApparelRenderOrderUtility.Unset;

            if (extension != null)
                ApparelRenderDirectionSettings.TryGetRenderOrder(
                    extension.renderOrderByRotation, facing, out thingDirectional);

            LayerRenderRule layerRule = GetLastLayerRule(apparel, Volatile.Read(ref currentSnapshot));
            int layerDirectional = ApparelRenderOrderUtility.Unset;
            int layerCommon = layerRule != null
                ? layerRule.RenderOrder
                : ApparelRenderOrderUtility.Unset;

            if (layerRule != null)
                ApparelRenderDirectionSettings.TryGetDirectionOrder(
                    layerRule.DirectionalRenderOrders, facing, out layerDirectional);

            return ApparelRenderRuleResolver.TryResolveRenderOrder(
                thingDirectional,
                thingCommon,
                layerDirectional,
                layerCommon,
                out renderOrder);
        }

        /// <summary>
        /// Returns whether this apparel should be drawn for the supplied facing.
        /// ThingDef values override direction defaults supplied by its LastLayer.
        /// </summary>
        public static bool IsVisibleInRotation(Apparel apparel, Rot4 facing)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return true;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            bool thingVisible = true;
            bool hasThingVisibility = extension != null
                && ApparelRenderDirectionSettings.TryGetVisibility(
                    extension.visibilityByRotation, facing, out thingVisible);
            if (extension == null)
                thingVisible = true;

            LayerRenderRule layerRule = GetLastLayerRule(apparel, Volatile.Read(ref currentSnapshot));
            bool layerVisible = true;
            bool hasLayerVisibility = layerRule != null
                && ApparelRenderDirectionSettings.TryGetDirectionValue(
                    layerRule.HasDirectionalVisibility,
                    layerRule.DirectionalVisibility,
                    facing,
                    out layerVisible);
            if (layerRule == null)
                layerVisible = true;

            return ApparelRenderRuleResolver.ResolveVisibility(
                hasThingVisibility,
                thingVisible,
                hasLayerVisibility,
                layerVisible);
        }

        /// <summary>
        /// Resolves explicit ThingDef areas first, otherwise unions every ApparelLayerDef
        /// default. The global all-area option applies only when the ThingDef extension is absent.
        /// A null ThingDef areas field means omitted XML and therefore layer-default inheritance;
        /// an empty but non-null list is an explicit no-coverage override.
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
            RenderRuleSnapshot snapshot = Volatile.Read(ref currentSnapshot);
            ApparelRenderCoverageSource source = ApparelRenderCoverageSourceResolver.Resolve(
                extension != null,
                extension != null && extension.areas != null,
                snapshot != null && snapshot.TreatMissingExtensionAsCoveringAllAreas);

            if (source == ApparelRenderCoverageSource.ThingDef)
            {
                AddValidAreas(result, extension.areas, headRenderCenter);
                return result;
            }

            if (source == ApparelRenderCoverageSource.AllAreas)
            {
                ApparelRenderArea[] allAreas = headRenderCenter ? HeadAreas : BodyAreas;
                for (int i = 0; i < allAreas.Length; i++)
                    result.Add(allAreas[i]);
                return result;
            }

            if (snapshot == null)
                return result;

            List<ApparelLayerDef> layers = apparel.def.apparel.layers;
            if (layers == null)
                return result;

            for (int i = 0; i < layers.Count; i++)
            {
                ApparelLayerDef layer = layers[i];
                if (layer == null)
                    continue;
                LayerRenderRule rule;
                if (snapshot.LayerRules.TryGetValue(layer.defName, out rule))
                    AddValidAreas(result, rule.Areas, headRenderCenter);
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

        private static LayerRenderRule GetLastLayerRule(
            Apparel apparel,
            RenderRuleSnapshot snapshot)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null
                || snapshot == null)
                return null;

            ApparelLayerDef lastLayer =
                ApparelLayerReferenceUtility.FindLastNonNull(apparel.def.apparel.layers);
            if (lastLayer == null)
                return null;

            LayerRenderRule rule;
            return snapshot.LayerRules.TryGetValue(lastLayer.defName, out rule)
                ? rule
                : null;
        }

        private static Rot4 RotationFromIndex(int index)
        {
            switch (index)
            {
                case 0: return Rot4.North;
                case 1: return Rot4.East;
                case 2: return Rot4.South;
                case 3: return Rot4.West;
                default: return Rot4.North;
            }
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
                new Dictionary<string, LayerRenderRule>(StringComparer.Ordinal));
        }
    }
}
