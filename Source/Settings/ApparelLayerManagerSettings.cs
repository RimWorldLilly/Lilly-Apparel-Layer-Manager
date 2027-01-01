using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager;
using Verse;

namespace Lilly.ApparelLayerManager.Settings
{
    public sealed class ApparelLayerOrderOverride : IExposable
    {
        public string DefName;
        public int DrawOrder;
        public ApparelLayerOrderOverride() { }
        public ApparelLayerOrderOverride(string defName, int drawOrder)
        {
            DefName = defName;
            DrawOrder = drawOrder;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref DefName, "defName", string.Empty);
            Scribe_Values.Look(ref DrawOrder, "drawOrder", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                DefName ??= string.Empty;
        }
    }

    public sealed class ApparelLayerRenderDefault : IExposable
    {
        public string DefName;
        public List<ApparelRenderArea> Areas = new List<ApparelRenderArea>();
        public bool Behind;
        public List<ApparelRenderBehindByRotation> BehindByRotation =
            new List<ApparelRenderBehindByRotation>();
        public bool IsUserOverride;

        public ApparelLayerRenderDefault() { }

        public ApparelLayerRenderDefault(
            string defName,
            bool behind,
            params ApparelRenderArea[] areas)
        {
            DefName = defName ?? string.Empty;
            Behind = behind;
            IsUserOverride = true;
            Areas = areas == null
                ? new List<ApparelRenderArea>()
                : areas.Distinct().ToList();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref DefName, "defName", string.Empty);
            Scribe_Collections.Look(ref Areas, "areas", LookMode.Value);
            Scribe_Values.Look(ref Behind, "behind", false);
            Scribe_Collections.Look(
                ref BehindByRotation, "behindByRotation", LookMode.Deep);
            Scribe_Values.Look(ref IsUserOverride, "isUserOverride", false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            DefName ??= string.Empty;
            Areas ??= new List<ApparelRenderArea>();
            BehindByRotation ??= new List<ApparelRenderBehindByRotation>();
            BehindByRotation.RemoveAll(entry =>
                entry == null || ApparelRenderDirectionSettings.RotationIndex(entry.rotation) < 0);
            BehindByRotation = BehindByRotation
                .GroupBy(entry => entry.rotation.AsInt)
                .Select(group => group.Last())
                .OrderBy(entry => entry.rotation.AsInt)
                .ToList();
            Areas = Areas
                .Where(area => Enum.IsDefined(typeof(ApparelRenderArea), area))
                .Distinct()
                .ToList();
        }
    }

    public sealed class ApparelLayerManagerSettings : ModSettings
    {
        public List<ApparelLayerOrderOverride> LayerOrderOverrides =
            new List<ApparelLayerOrderOverride>();

        public List<ApparelLayerRenderDefault> LayerRenderDefaults =
            new List<ApparelLayerRenderDefault>();

        public bool TreatApparelWithoutExtensionAsCoveringAllAreas;

        public List<string> HeadAttachedLayerPatterns = new List<string>();

        // This marker allows older settings files to receive the new defaults once,
        // while preserving intentional empty lists in settings written by this version.
        public bool RenderSettingsDefaultsInitialized;
        public bool LayerDefaultOriginsInitialized;
        public bool EarringsPatternDefaultInitialized;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref LayerOrderOverrides, "layerOrderOverrides", LookMode.Deep);
            Scribe_Collections.Look(ref LayerRenderDefaults, "layerRenderDefaults", LookMode.Deep);
            Scribe_Values.Look(
                ref TreatApparelWithoutExtensionAsCoveringAllAreas,
                "treatApparelWithoutExtensionAsCoveringAllAreas",
                false);
            Scribe_Collections.Look(
                ref HeadAttachedLayerPatterns,
                "headAttachedLayerPatterns",
                LookMode.Value);
            Scribe_Values.Look(
                ref RenderSettingsDefaultsInitialized,
                "renderSettingsDefaultsInitialized",
                false);
            Scribe_Values.Look(
                ref LayerDefaultOriginsInitialized,
                "layerDefaultOriginsInitialized",
                false);
            Scribe_Values.Look(
                ref EarringsPatternDefaultInitialized,
                "earringsPatternDefaultInitialized",
                false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            LayerOrderOverrides ??= new List<ApparelLayerOrderOverride>();
            LayerOrderOverrides.RemoveAll(item =>
                item == null || string.IsNullOrWhiteSpace(item.DefName));
            LayerOrderOverrides = LayerOrderOverrides
                .GroupBy(item => item.DefName, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();

            LayerRenderDefaults ??= new List<ApparelLayerRenderDefault>();
            LayerRenderDefaults.RemoveAll(item =>
                item == null || string.IsNullOrWhiteSpace(item.DefName));
            foreach (ApparelLayerRenderDefault entry in LayerRenderDefaults)
                entry.EnsureDefaults();

            LayerRenderDefaults = LayerRenderDefaults
                .GroupBy(item => item.DefName, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();

            if (!LayerDefaultOriginsInitialized)
            {
                // Legacy values were entered through the old settings UI. Preserve
                // them as explicit choices before adding new mod-authored defaults.
                foreach (ApparelLayerRenderDefault entry in LayerRenderDefaults)
                    entry.IsUserOverride = true;
                LayerDefaultOriginsInitialized = true;
            }

            HeadAttachedLayerPatterns ??= new List<string>();

            // Seed missing vanilla defaults on every normalization pass. Existing
            // entries are preserved, and these records are not user overrides.
            AddLayerRenderDefault("Middle", true,
                ApparelRenderArea.TorsoUpper, ApparelRenderArea.TorsoLower);
            AddLayerRenderDefault("Shell", true,
                ApparelRenderArea.TorsoUpper, ApparelRenderArea.TorsoLower);
            AddLayerRenderDefault("Belt", false, ApparelRenderArea.WaistAccessory);
            AddLayerRenderDefault("Overhead", false, ApparelRenderArea.HeadTop);
            AddLayerRenderDefault("EyeCover", false, ApparelRenderArea.Eyes);

            if (!RenderSettingsDefaultsInitialized)
            {
                if (HeadAttachedLayerPatterns.Count == 0)
                {
                    HeadAttachedLayerPatterns.Add("*_Overhead");
                    HeadAttachedLayerPatterns.Add("*_EyeCover");
                    HeadAttachedLayerPatterns.Add("*_Earrings");
                    HeadAttachedLayerPatterns.Add("*_Halo");
                }

                RenderSettingsDefaultsInitialized = true;
            }

            if (!EarringsPatternDefaultInitialized)
            {
                // Existing settings predate the earrings layer convention.
                foreach (string pattern in new[] { "*_Earrings", "*_Halo" })
                {
                    if (!HeadAttachedLayerPatterns.Any(existing =>
                        string.Equals(existing, pattern,
                            StringComparison.OrdinalIgnoreCase)))
                        HeadAttachedLayerPatterns.Add(pattern);
                }

                EarringsPatternDefaultInitialized = true;
            }

            HeadAttachedLayerPatterns = HeadAttachedLayerPatterns
                .Where(pattern => !string.IsNullOrWhiteSpace(pattern))
                .Select(pattern => pattern.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void AddLayerRenderDefault(
            string defName,
            bool behind,
            params ApparelRenderArea[] areas)
        {
            if (LayerRenderDefaults.Any(entry =>
                string.Equals(entry.DefName, defName, StringComparison.Ordinal)))
                return;

            ApparelLayerRenderDefault builtIn =
                new ApparelLayerRenderDefault(defName, behind, areas);
            builtIn.IsUserOverride = false;
            LayerRenderDefaults.Add(builtIn);
        }
    }
}
