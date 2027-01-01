using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager.Defs;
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
        public List<ApparelRenderCoverageArea> Areas = new List<ApparelRenderCoverageArea>();
        public bool Behind;

        public ApparelLayerRenderDefault() { }

        public ApparelLayerRenderDefault(
            string defName,
            IEnumerable<ApparelRenderCoverageArea> areas,
            bool behind)
        {
            DefName = defName;
            Areas = (areas ?? Enumerable.Empty<ApparelRenderCoverageArea>()).Distinct().ToList();
            Behind = behind;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref DefName, "defName", string.Empty);
            Scribe_Collections.Look(ref Areas, "areas", LookMode.Value);
            Scribe_Values.Look(ref Behind, "behind", false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                DefName ??= string.Empty;
                Areas ??= new List<ApparelRenderCoverageArea>();
                Areas = Areas.Distinct().ToList();
            }
        }
    }

    public sealed class ApparelLayerManagerSettings : ModSettings
    {
        public List<ApparelLayerOrderOverride> LayerOrderOverrides =
            new List<ApparelLayerOrderOverride>();

        // These are defaults keyed by ApparelLayerDef DefName. Missing entries intentionally
        // have no coverage area and do not hide any apparel.
        public List<ApparelLayerRenderDefault> LayerRenderDefaults =
            new List<ApparelLayerRenderDefault>();

        // Glob patterns use '*' for any sequence and '?' for one character.
        public List<string> HeadLayerPatterns = new List<string>
        {
            "*_Overhead",
            "*_EyeCover"
        };

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref LayerOrderOverrides, "layerOrderOverrides", LookMode.Deep);
            Scribe_Collections.Look(ref LayerRenderDefaults, "layerRenderDefaults", LookMode.Deep);
            Scribe_Collections.Look(ref HeadLayerPatterns, "headLayerPatterns", LookMode.Value);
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
            LayerRenderDefaults = LayerRenderDefaults
                .GroupBy(item => item.DefName, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();

            // A null collection means a new settings file or an older version. An empty
            // collection is a valid user choice that disables custom head-layer patterns.
            HeadLayerPatterns ??= new List<string> { "*_Overhead", "*_EyeCover" };
            HeadLayerPatterns = HeadLayerPatterns
                .Where(pattern => !string.IsNullOrWhiteSpace(pattern))
                .Select(pattern => pattern.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public ApparelLayerRenderDefault GetLayerRenderDefault(string defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
                return null;

            EnsureDefaults();
            return LayerRenderDefaults.FirstOrDefault(item =>
                string.Equals(item.DefName, defName, StringComparison.Ordinal));
        }

        public void SetLayerRenderDefault(
            string defName,
            IEnumerable<ApparelRenderCoverageArea> areas,
            bool behind)
        {
            if (string.IsNullOrWhiteSpace(defName))
                return;

            EnsureDefaults();
            List<ApparelRenderCoverageArea> normalized =
                (areas ?? Enumerable.Empty<ApparelRenderCoverageArea>())
                .Distinct()
                .ToList();

            int index = LayerRenderDefaults.FindIndex(item =>
                string.Equals(item.DefName, defName, StringComparison.Ordinal));

            // An empty, non-behind rule is equivalent to having no configured rule.
            if (normalized.Count == 0 && !behind)
            {
                if (index >= 0)
                    LayerRenderDefaults.RemoveAt(index);
                return;
            }

            ApparelLayerRenderDefault rule =
                new ApparelLayerRenderDefault(defName, normalized, behind);
            if (index >= 0)
                LayerRenderDefaults[index] = rule;
            else
                LayerRenderDefaults.Add(rule);
        }
    }
}
