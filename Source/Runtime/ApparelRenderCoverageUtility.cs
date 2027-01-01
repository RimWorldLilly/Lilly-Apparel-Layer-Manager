using System;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Resolves apparel-level render behavior from explicit ThingDef data or layer defaults.
    /// </summary>
    public static class ApparelRenderCoverageUtility
    {
        /// <summary>
        /// An existing ThingDef extension is authoritative. Otherwise, the final ApparelLayerDef
        /// provides the deterministic Behind fallback for apparel with multiple layers.
        /// </summary>
        public static bool IsBehind(Apparel apparel)
        {
            if (apparel == null || apparel.def == null || apparel.def.apparel == null)
                return false;

            ApparelRenderCoverageExtension extension =
                apparel.def.GetModExtension<ApparelRenderCoverageExtension>();
            if (extension != null)
                return extension.Behind;

            ApparelLayerDef lastLayer = apparel.def.apparel.LastLayer;
            if (lastLayer == null)
                return false;

            ApparelLayerManagerSettings settings =
                ApparelLayerManagerMod.Instance != null
                    ? ApparelLayerManagerMod.Instance.Settings
                    : null;
            if (settings == null || settings.LayerRenderDefaults == null)
                return false;

            for (int i = 0; i < settings.LayerRenderDefaults.Count; i++)
            {
                ApparelLayerRenderDefault entry = settings.LayerRenderDefaults[i];
                if (entry != null
                    && string.Equals(entry.DefName, lastLayer.defName, StringComparison.Ordinal))
                {
                    return entry.Behind;
                }
            }

            return false;
        }
    }
}