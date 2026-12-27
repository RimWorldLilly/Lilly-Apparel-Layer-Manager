using System;
using System.Collections.Generic;
using System.Linq;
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

    public sealed class ApparelLayerManagerSettings : ModSettings
    {
        public List<ApparelLayerOrderOverride> LayerOrderOverrides =
            new List<ApparelLayerOrderOverride>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref LayerOrderOverrides, "layerOrderOverrides", LookMode.Deep);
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
        }
    }
}