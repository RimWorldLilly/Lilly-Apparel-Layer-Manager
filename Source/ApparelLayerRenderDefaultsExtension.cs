using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Optional defaults supplied by the mod that defines an ApparelLayerDef.
    /// Manager user settings can override coverage and the common Behind value.
    /// Directional rendering fields are used as defaults for apparel ThingDefs.
    /// </summary>
    public sealed class ApparelLayerRenderDefaultsExtension : DefModExtension
    {
        public List<ApparelRenderArea> areas = new List<ApparelRenderArea>();
        public bool Behind;

        // An unset common order leaves the vanilla node layer unchanged.
        public int renderOrder = ApparelRenderDirectionSettings.UnsetRenderOrder;
        public List<ApparelRenderOrderByRotation> renderOrderByRotation =
            new List<ApparelRenderOrderByRotation>();
        public List<ApparelRenderBehindByRotation> behindByRotation =
            new List<ApparelRenderBehindByRotation>();
        public List<ApparelRenderVisibilityByRotation> visibilityByRotation =
            new List<ApparelRenderVisibilityByRotation>();
    }
}
