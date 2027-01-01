using System;
using System.Reflection;
using HarmonyLib;
using Lilly.ApparelLayerManager.Runtime;
using Lilly.ApparelLayerManager.Settings;
using Lilly.ApparelLayerManager.UI;
using Verse;
using UnityEngine;

namespace Lilly.ApparelLayerManager
{
    public sealed class ApparelLayerManagerMod : Mod
    {
        public static ApparelLayerManagerMod Instance { get; private set; }
        public ApparelLayerManagerSettings Settings { get; }

        public ApparelLayerManagerMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<ApparelLayerManagerSettings>();
            Settings.EnsureDefaults();
            ApparelRenderCoverageUtility.RefreshSnapshot(Settings);
            InitializeHarmonyPatches();

            LongEventHandler.QueueLongEvent(
                () =>
                {
                    try
                    {
                        Settings.EnsureDefaults();
                        ApparelRenderCoverageUtility.RefreshSnapshot(Settings);
                        int changed = ApparelLayerOrderController.ApplyStoredSettings(Settings);
                        if (changed > 0)
                            Log.Message("[Lilly Apparel Layer Manager] Loaded " + changed + " apparel layer order override(s).");
                    }
                    catch (Exception ex)
                    {
                        Log.Error("[Lilly Apparel Layer Manager] Failed to apply saved settings:\n" + ex);
                    }
                },
                "Lilly Apparel Layer Manager - Apply saved layer order",
                false,
                ex => Log.Error("[Lilly Apparel Layer Manager] Startup apply failed:\n" + ex),
                false,
                false);
        }

        internal const string HarmonyId = "Lilly.ApparelLayerManager";
        private static bool harmonyInitialized;

        private static void InitializeHarmonyPatches()
        {
            if (harmonyInitialized)
                return;

            try
            {
                new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
                harmonyInitialized = true;
                Log.Message("[Lilly Apparel Layer Manager] Harmony patches initialized.");
            }
            catch (Exception ex)
            {
                Log.Error("[Lilly Apparel Layer Manager] Harmony initialization failed:\\n" + ex);
            }
        }

        public override string SettingsCategory()
        {
            return "LillyApparelLayerManager.SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            base.DoSettingsWindowContents(inRect);
            Settings.EnsureDefaults();

            const float sectionHeaderHeight = 24f;
            const float buttonHeight = 32f;
            const float buttonWidth = 228f;
            const float gap = 6f;
            float y = inRect.y + 2f;

            DrawSectionHeader(
                inRect, ref y,
                "LillyApparelLayerManager.LayerOrderSection".Translate(),
                "LillyApparelLayerManager.OpenManager".Translate(),
                buttonWidth, buttonHeight,
                () => Find.WindowStack.Add(new ApparelLayerManagerWindow(this)));
            Widgets.Label(
                new Rect(inRect.x, y, inRect.width, 34f),
                "LillyApparelLayerManager.LayerOrderDescription".Translate());
            y += 40f;

            DrawSectionHeader(
                inRect, ref y,
                "LillyApparelLayerManager.RenderingDefaultsSection".Translate(),
                "LillyApparelLayerManager.EditLayerDefaults".Translate(),
                buttonWidth, buttonHeight,
                () => Find.WindowStack.Add(new ApparelLayerRenderDefaultsWindow(this)));

            bool oldGlobalCoverage = Settings.TreatApparelWithoutExtensionAsCoveringAllAreas;
            bool newGlobalCoverage = SettingsCheckboxRow.Draw(
                new Rect(inRect.x, y, inRect.width, 30f),
                "LillyApparelLayerManager.TreatMissingExtensionAsAllAreas".Translate(),
                oldGlobalCoverage,
                "LillyApparelLayerManager.TreatMissingExtensionAsAllAreasTooltip".Translate());
            if (newGlobalCoverage != oldGlobalCoverage)
            {
                Settings.TreatApparelWithoutExtensionAsCoveringAllAreas = newGlobalCoverage;
                WriteSettings();
                ApparelRenderCoverageUtility.NotifyRenderingRulesChanged();
            }
            y += 34f;
            Text.Font = GameFont.Tiny;
            Widgets.Label(
                new Rect(inRect.x + 4f, y, inRect.width - 8f, 54f),
                "LillyApparelLayerManager.TreatMissingExtensionAsAllAreasHelp".Translate());
            Text.Font = GameFont.Small;
            y += 56f;
            Widgets.Label(
                new Rect(inRect.x, y, inRect.width, 42f),
                "LillyApparelLayerManager.RenderingDevelopmentNotice".Translate());
            y += 46f + gap;

            DrawSectionHeader(
                inRect, ref y,
                "LillyApparelLayerManager.HeadLayersSection".Translate(),
                "LillyApparelLayerManager.EditHeadPatterns".Translate(),
                buttonWidth, buttonHeight,
                () => Find.WindowStack.Add(new HeadAttachedLayerPatternsWindow(this)));
            Widgets.Label(
                new Rect(inRect.x, y, inRect.width, sectionHeaderHeight),
                "LillyApparelLayerManager.HeadPatternsSummary".Translate(
                    Settings.HeadAttachedLayerPatterns.Count));
        }

        private static void DrawSectionHeader(
            Rect inRect,
            ref float y,
            string title,
            string buttonLabel,
            float buttonWidth,
            float buttonHeight,
            Action onClick)
        {
            const float gap = 6f;
            Rect titleRect = new Rect(inRect.x, y, Mathf.Max(1f, inRect.width - buttonWidth - gap), buttonHeight);
            Rect buttonRect = new Rect(inRect.xMax - buttonWidth, y, buttonWidth, buttonHeight);
            Text.Font = GameFont.Small;
            Widgets.Label(titleRect, title);
            if (Widgets.ButtonText(buttonRect, buttonLabel))
                onClick?.Invoke();
            y += buttonHeight + gap;
        }
    }
}
