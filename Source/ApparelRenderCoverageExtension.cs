using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Optional ThingDef extension for apparel-specific render coverage and depth.
    /// When present, its areas and Behind values override the ApparelLayerDef defaults.
    /// </summary>
    public sealed class ApparelRenderCoverageExtension : DefModExtension
    {
        // Keep the field name lowercase to match the public XML schema: <areas>.
        public List<ApparelRenderArea> areas = new List<ApparelRenderArea>();

        // True places the apparel behind the pawn's matching head/body render center.
        public bool Behind;
    }
}
