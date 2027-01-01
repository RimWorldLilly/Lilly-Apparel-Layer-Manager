using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Optional ThingDef extension for apparel-specific render coverage, depth,
    /// direction-specific order, and direction visibility.
    /// </summary>
    public sealed class ApparelRenderCoverageExtension : DefModExtension
    {
        // Keep the field name lowercase to match the public XML schema: <areas>.
        public List<ApparelRenderArea> areas = new List<ApparelRenderArea>();

        // True places the apparel behind the pawn's matching head/body render center.
        // This common value retains the behavior of older Manager versions.
        public bool Behind;

        // A configured ThingDef order takes priority over its ApparelLayerDef default.
        public int renderOrder = ApparelRenderDirectionSettings.UnsetRenderOrder;
        public List<ApparelRenderOrderByRotation> renderOrderByRotation =
            new List<ApparelRenderOrderByRotation>();

        // When directional entries are present, missing directions use Behind unless
        // inheritLayerBehindDefaultsForMissingRotations is enabled.
        public List<ApparelRenderBehindByRotation> behindByRotation =
            new List<ApparelRenderBehindByRotation>();
        public bool inheritLayerBehindDefaultsForMissingRotations;

        // An explicit entry can hide this apparel in one facing. Missing entries inherit
        // the ApparelLayerDef visibility default, or remain visible when no default exists.
        public List<ApparelRenderVisibilityByRotation> visibilityByRotation =
            new List<ApparelRenderVisibilityByRotation>();
    }
}
