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

        // Merged view of the legacy ThingDef extension and the short-form RenderExtension.
        // Legacy values win where set; RenderExtension fills omitted fields.
        private sealed class ThingRenderData
        {
            public bool Present;
            public List<ApparelRenderArea> Areas;
            public bool Behind;
            public int RenderOrder = ApparelRenderOrderUtility.Unset;
            public readonly bool[] HasDirectionalBehind = new bool[4];
            public readonly bool[] DirectionalBehind = new bool[4];
            public readonly int[] DirectionalOrders =
            {
                ApparelRenderOrderUtility.Unset,
                ApparelRenderOrderUtility.Unset,
                ApparelRenderOrderUtility.Unset,
                ApparelRenderOrderUtility.Unset
            };
            public List<ApparelRenderVisibilityByRotation> VisibilityByRotation;
        }

        private static ThingRenderData GetThingRenderData(ThingDef def)
        {
            ThingRenderData data = new ThingRenderData();
            if (def == null)
                return data;

            ApparelRenderCoverageExtension legacy =
                def.GetModExtension<ApparelRenderCoverageExtension>();
            RenderExtension shortForm = def.GetModExtension<RenderExtension>();

            if (legacy == null && shortForm == null)
                return data;

            data.Present = true;
            data.Areas = legacy != null ? legacy.areas
                : (shortForm != null && shortForm.ParsedAreas != null
                    ? new List<ApparelRenderArea>(shortForm.ParsedAreas)
                    : null);
            data.Behind = legacy != null ? legacy.Behind
                : (shortForm != null && shortForm.behind.HasValue && shortForm.behind.Value);
            data.RenderOrder = legacy != null && legacy.renderOrder != ApparelRenderOrderUtility.Unset
                ? legacy.renderOrder
                : (shortForm != null ? shortForm.renderOrder : ApparelRenderOrderUtility.Unset);
            data.VisibilityByRotation = legacy != null ? legacy.visibilityByRotation : null;

            if (legacy != null)
            {
                ApparelRenderDirectionSettings.CopyBehindValues(
                    legacy.behindByRotation, data.HasDirectionalBehind, data.DirectionalBehind);
                ApparelRenderDirectionSettings.CopyRenderOrders(
                    legacy.renderOrderByRotation, data.DirectionalOrders);
            }

            if (shortForm != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!data.HasDirectionalBehind[i])
                    {
                        bool? b = shortForm.BehindForIndex(i);
                        if (b.HasValue)
                        {
                            data.HasDirectionalBehind[i] = true;
                            data.DirectionalBehind[i] = b.Value;
                        }
                    }
                    if (data.DirectionalOrders[i] == ApparelRenderOrderUtility.Unset)
                    {
                        int o = shortForm.OrderForIndex(i);
                        if (o != ApparelRenderOrderUtility.Unset)
                            data.DirectionalOrders[i] = ApparelRenderOrderUtility.Clamp(o);
                    }
                }
            }

            return data;
        }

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
                RenderExtension layerShort =
                    layer.GetModExtension<RenderExtension>();
                if (layerShort != null && !layerShort.HasAnyValue)
                    layerShort = null;

                ApparelRenderArea[] resolvedAreas;
                bool resolvedBehind;
                bool hasResolved = ApparelLayerDefaultSourceResolver.TryResolve(
                    hasUserOverride,
                    hasUserOverride ? saved.Areas : null,
                    hasUserOverride && saved.Behind,
                    modDefaults != null || layerShort != null,
                    modDefaults != null ? modDefaults.areas
                        : (layerShort != null ? layerShort.ParsedAreas : null),
                    modDefaults != null ? modDefaults.Behind
                        : (layerShort != null && layerShort.behind.HasValue && layerShort.behind.Value),
                    out resolvedAreas,
                    out resolvedBehind);

                if (!hasResolved && modDefaults == null && layerShort == null)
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
                else if (layerShort != null)
                {
                    if (layerShort.renderOrder != ApparelRenderOrderUtility.Unset)
                        rule.RenderOrder = ApparelRenderOrderUtility.Clamp(layerShort.renderOrder);
                    for (int dirIndex = 0; dirIndex < 4; dirIndex++)
                    {
                        int o = layerShort.OrderForIndex(dirIndex);
                        if (o != ApparelRenderOrderUtility.Unset)
                            rule.DirectionalRenderOrders[dirIndex] = ApparelRenderOrderUtility.Clamp(o);
                    }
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
                    else if (layerShort != null)
                    {
                        for (int rotation = 0; rotation < 4; rotation++)
                        {
                            if (rule.HasDirectionalBehind[rotation])
                                continue;
                            bool? defBehind = layerShort.BehindForIndex(rotation);
                            if (defBehind.HasValue)
                            {
                                rule.HasDirectionalBehind[rotation] = true;
                                rule.DirectionalBehind[rotation] = defBehind.Value;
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
                else if (layerShort != null)
                {
                    for (int rotation = 0; rotation < 4; rotation++)
                    {
                        bool? defBehind = layerShort.BehindForIndex(rotation);
                        if (defBehind.HasValue)
                        {
                            rule.HasDirectionalBehind[rotation] = true;
                            rule.DirectionalBehind[rotation] = defBehind.Value;
                        }
                    }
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

            ThingRenderData thing = GetThingRenderData(apparel.def);
            if (thing.Present)
                return thing.Behind;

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

            ThingRenderData thing = GetThingRenderData(apparel.def);
            LayerRenderRule layerRule = GetLastLayerRule(apparel, Volatile.Read(ref currentSnapshot));

            int facingIndex = ApparelRenderDirectionSettings.RotationIndex(facing);
            bool hasThingDirectionalBehind = thing.Present && facingIndex >= 0
                && thing.HasDirectionalBehind[facingIndex];
            bool thingDirectionalBehind = hasThingDirectionalBehind
                ? thing.DirectionalBehind[facingIndex] : false;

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
                thing.Present,
                hasThingDirectionalBehind,
                thingDirectionalBehind,
                false,
                thing.Present && thing.Behind,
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

            ThingRenderData thing = GetThingRenderData(apparel.def);
            int facingIndex = ApparelRenderDirectionSettings.RotationIndex(facing);
            int thingDirectional = ApparelRenderOrderUtility.Unset;
            int thingCommon = thing.Present ? thing.RenderOrder : ApparelRenderOrderUtility.Unset;

            if (thing.Present && facingIndex >= 0)
                thingDirectional = thing.DirectionalOrders[facingIndex];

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

            ThingRenderData thing = GetThingRenderData(apparel.def);
            bool thingVisible = true;
            bool hasThingVisibility = thing.Present
                && ApparelRenderDirectionSettings.TryGetVisibility(
                    thing.VisibilityByRotation, facing, out thingVisible);
            if (!thing.Present)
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

            ThingRenderData thing = GetThingRenderData(apparel.def);
            RenderRuleSnapshot snapshot = Volatile.Read(ref currentSnapshot);
            ApparelRenderCoverageSource source = ApparelRenderCoverageSourceResolver.Resolve(
                thing.Present,
                thing.Present && thing.Areas != null,
                snapshot != null && snapshot.TreatMissingExtensionAsCoveringAllAreas);

            if (source == ApparelRenderCoverageSource.ThingDef)
            {
                AddValidAreas(result, thing.Areas, headRenderCenter);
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
