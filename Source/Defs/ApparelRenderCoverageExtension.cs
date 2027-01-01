using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager.Defs
{
    /// <summary>
    /// Semantic coverage areas used only by the Apparel Layer Manager's render filter.
    /// These are deliberately independent of vanilla body-part coverage.
    /// </summary>
    public enum ApparelRenderCoverageArea
    {
        TorsoUpper,
        TorsoLower,
        ChestAccessory,
        WaistAccessory,
        BackAccessory,
        Eyes,
        Ears,
        HeadTop
    }

    /// <summary>
    /// Optional per-ThingDef override. When present, its areas and Behind value are
    /// authoritative; otherwise the manager uses the defaults assigned to ApparelLayerDefs.
    /// </summary>
    public sealed class ApparelRenderCoverageExtension : DefModExtension
    {
        public List<ApparelRenderCoverageArea> areas;
        public bool Behind;
    }
}
