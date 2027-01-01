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
        // Null means omitted XML and inherits the union of all apparel layer defaults.
        // An explicitly present empty <areas /> is an intentional no-coverage override.
        public List<ApparelRenderArea> areas;

        // True places the apparel behind the pawn's matching head/body render center.
        // This common value retains the behavior of older Manager versions.
        public bool Behind;

        // A configured ThingDef order takes priority over its ApparelLayerDef default.
        public int renderOrder = ApparelRenderOrderUtility.Unset;
        public List<ApparelRenderOrderByRotation> renderOrderByRotation =
            new List<ApparelRenderOrderByRotation>();

        // Explicit directions override Behind. Missing directions retain the common
        // ThingDef Behind value unless layer-default inheritance is explicitly enabled.
        public List<ApparelRenderBehindByRotation> behindByRotation =
            new List<ApparelRenderBehindByRotation>();
        public bool inheritLayerBehindDefaultsForMissingRotations;

        // An explicit entry can hide this apparel in one facing. Missing entries inherit
        // the ApparelLayerDef visibility default, or remain visible when no default exists.
        public List<ApparelRenderVisibilityByRotation> visibilityByRotation =
            new List<ApparelRenderVisibilityByRotation>();
    }
}
