using System;
using System.Collections.Generic;
using System.Reflection;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Runtime
{
    public static class ApparelLayerOrderController
    {
        private static readonly Dictionary<string, int> OriginalDrawOrders =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private static bool originalValuesCaptured;
        private static MethodInfo sortWornApparelMethod;
        private static MethodInfo recacheOutfitStandMethod;
        private static bool pawnSortWarningLogged;
        private static bool outfitStandWarningLogged;

        public static void CaptureOriginalValues()
        {
            if (originalValuesCaptured) return;
            OriginalDrawOrders.Clear();
            foreach (ApparelLayerDef layer in DefDatabase<ApparelLayerDef>.AllDefsListForReading)
            {
                if (layer == null || string.IsNullOrWhiteSpace(layer.defName)) continue;
                OriginalDrawOrders[layer.defName] = layer.drawOrder;
            }
            originalValuesCaptured = true;
        }

        public static int GetOriginalDrawOrder(ApparelLayerDef layer)
        {
            if (layer == null) return 0;
            CaptureOriginalValues();
            if (OriginalDrawOrders.TryGetValue(layer.defName, out int original)) return original;
            OriginalDrawOrders[layer.defName] = layer.drawOrder;
            return layer.drawOrder;
        }

        public static int ApplyStoredSettings(ApparelLayerManagerSettings settings)
        {
            if (settings == null) return 0;
            CaptureOriginalValues();
            settings.EnsureDefaults();

            Dictionary<string, int> overrides = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (ApparelLayerOrderOverride entry in settings.LayerOrderOverrides)
                if (entry != null && !string.IsNullOrWhiteSpace(entry.DefName))
                    overrides[entry.DefName] = entry.DrawOrder;

            int changed = 0;
            List<string> changedLayers = new List<string>();
            int loadedLayerCount = 0;
            foreach (ApparelLayerDef layer in DefDatabase<ApparelLayerDef>.AllDefsListForReading)
            {
                if (layer == null || string.IsNullOrWhiteSpace(layer.defName)) continue;
                loadedLayerCount++;
                if (!OriginalDrawOrders.TryGetValue(layer.defName, out int original))
                {
                    original = layer.drawOrder;
                    OriginalDrawOrders[layer.defName] = original;
                }

                int target = overrides.TryGetValue(layer.defName, out int configured)
                    ? configured : original;
                if (layer.drawOrder == target) continue;
                layer.drawOrder = target;
                changed++;
                changedLayers.Add(layer.defName + "=" + target);
            }

            Log.Message("[Lilly Apparel Layer Manager][Trace] DrawOrderApply: loadedLayers="
                + loadedLayerCount + "; savedOverrides=" + overrides.Count
                + "; changedLayers=" + changed
                + "; changed=" + (changed > 0)
                + "; affectedDefNames=" + (changedLayers.Count == 0 ? "<none>" : string.Join(", ", changedLayers)));

            if (changed > 0)
                RefreshRuntimeApparelOrdering();
            else
                Log.Message("[Lilly Apparel Layer Manager][Trace] Runtime refresh skipped because no loaded ApparelLayerDef.drawOrder value changed.");

            return changed;
        }

        public static int SaveAndApply(ApparelLayerManagerSettings settings, IDictionary<string, int> workingValues)
        {
            if (settings == null || workingValues == null) return 0;
            CaptureOriginalValues();
            settings.EnsureDefaults();

            foreach (ApparelLayerDef layer in DefDatabase<ApparelLayerDef>.AllDefsListForReading)
            {
                if (layer == null || string.IsNullOrWhiteSpace(layer.defName)
                    || !workingValues.TryGetValue(layer.defName, out int value)) continue;

                int original = GetOriginalDrawOrder(layer);
                int index = settings.LayerOrderOverrides.FindIndex(entry =>
                    entry != null && string.Equals(entry.DefName, layer.defName, StringComparison.Ordinal));
                if (value == original)
                {
                    if (index >= 0) settings.LayerOrderOverrides.RemoveAt(index);
                }
                else if (index >= 0) settings.LayerOrderOverrides[index].DrawOrder = value;
                else settings.LayerOrderOverrides.Add(new ApparelLayerOrderOverride(layer.defName, value));
            }
            return ApplyStoredSettings(settings);
        }

        public static int ResetAll(ApparelLayerManagerSettings settings)
        {
            if (settings == null) return 0;
            CaptureOriginalValues();
            settings.LayerOrderOverrides.Clear();
            return ApplyStoredSettings(settings);
        }

        private static void RefreshRuntimeApparelOrdering()
        {
            ApparelRenderCoverageUtility.NotifyRenderingRulesChanged(false);
            if (Current.ProgramState != ProgramState.Playing || Current.Game == null) return;
            RefreshPawnApparelOrder();
            RefreshOutfitStandGraphics();
        }

        private static void RefreshPawnApparelOrder()
        {
            if (sortWornApparelMethod == null)
                sortWornApparelMethod = typeof(Pawn_ApparelTracker).GetMethod(
                    "SortWornApparelIntoDrawOrder", BindingFlags.Instance | BindingFlags.NonPublic);

            if (sortWornApparelMethod == null)
            {
                if (!pawnSortWarningLogged)
                {
                    Log.Warning("[Lilly Apparel Layer Manager] Pawn apparel sort method was not found; Def values changed but worn lists were not refreshed.");
                    pawnSortWarningLogged = true;
                }
                return;
            }

            int pawnCount = 0;
            int refreshedPawnCount = 0;
            int failedPawnCount = 0;
            foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
            {
                if (pawn == null || pawn.apparel == null) continue;
                pawnCount++;
                try
                {
                    sortWornApparelMethod.Invoke(pawn.apparel, null);
                    pawn.apparel.Notify_ApparelChanged();
                    refreshedPawnCount++;
                }
                catch (Exception ex)
                {
                    failedPawnCount++;
                    if (!pawnSortWarningLogged)
                    {
                        Log.Warning("[Lilly Apparel Layer Manager] Failed to refresh worn apparel order: " + ex);
                        pawnSortWarningLogged = true;
                    }
                }
            }

            Log.Message("[Lilly Apparel Layer Manager][Trace] PawnRefresh: eligiblePawns="
                + pawnCount + "; refreshed=" + refreshedPawnCount
                + "; failed=" + failedPawnCount
                + "; action=SortWornApparelIntoDrawOrder+Notify_ApparelChanged.");
        }

        private static void RefreshOutfitStandGraphics()
        {
            if (recacheOutfitStandMethod == null)
                recacheOutfitStandMethod = typeof(Building_OutfitStand).GetMethod(
                    "RecacheGraphics", BindingFlags.Instance | BindingFlags.NonPublic);

            if (recacheOutfitStandMethod == null)
            {
                if (!outfitStandWarningLogged)
                {
                    Log.Warning("[Lilly Apparel Layer Manager] Outfit stand graphics cache method was not found.");
                    outfitStandWarningLogged = true;
                }
                return;
            }

            int standCount = 0;
            int refreshedStandCount = 0;
            int failedStandCount = 0;
            foreach (Map map in Find.Maps)
            {
                if (map == null || map.listerThings == null) continue;
                List<Thing> things = map.listerThings.AllThings;
                for (int i = 0; i < things.Count; i++)
                {
                    Building_OutfitStand stand = things[i] as Building_OutfitStand;
                    if (stand == null) continue;
                    standCount++;
                    try
                    {
                        recacheOutfitStandMethod.Invoke(stand, null);
                        refreshedStandCount++;
                    }
                    catch (Exception ex)
                    {
                        failedStandCount++;
                        if (!outfitStandWarningLogged)
                        {
                            Log.Warning("[Lilly Apparel Layer Manager] Failed to refresh an outfit stand: " + ex);
                            outfitStandWarningLogged = true;
                        }
                    }
                }
            }

            Log.Message("[Lilly Apparel Layer Manager][Trace] OutfitStandRefresh: found="
                + standCount + "; refreshed=" + refreshedStandCount
                + "; failed=" + failedStandCount + ".");
        }
    }
}