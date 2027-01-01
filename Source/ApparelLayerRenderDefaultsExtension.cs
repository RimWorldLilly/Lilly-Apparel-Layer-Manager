using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Optional defaults supplied by the mod that defines an ApparelLayerDef.
    /// Manager user settings can override these values without changing the source Def.
    /// </summary>
    public sealed class ApparelLayerRenderDefaultsExtension : DefModExtension
    {
        public List<ApparelRenderArea> areas = new List<ApparelRenderArea>();
        public bool Behind;
    }
}
