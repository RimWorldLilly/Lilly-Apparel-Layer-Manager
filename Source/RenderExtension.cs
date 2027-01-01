using System;
using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Short-form unified render extension usable on both ThingDef apparel and
    /// ApparelLayerDef. Directional values use flat fields instead of entry lists:
    /// <c>&lt;southBehind&gt;true&lt;/southBehind&gt;</c>. Omitted fields inherit.
    /// Legacy classes ApparelRenderCoverageExtension and
    /// ApparelLayerRenderDefaultsExtension keep working unchanged.
    /// </summary>
    public sealed class RenderExtension : DefModExtension
    {
        // Comma-separated area ids, e.g. "TorsoUpper,TorsoLower". Null/omitted = inherit.
        public string areas;

        // Common Behind for all facings. Null = inherit.
        public bool? behind;

        public bool? northBehind;
        public bool? eastBehind;
        public bool? southBehind;
        public bool? westBehind;

        // Common render order. Unset = inherit/vanilla.
        public int renderOrder = ApparelRenderOrderUtility.Unset;

        public int northOrder = ApparelRenderOrderUtility.Unset;
        public int eastOrder = ApparelRenderOrderUtility.Unset;
        public int southOrder = ApparelRenderOrderUtility.Unset;
        public int westOrder = ApparelRenderOrderUtility.Unset;

        internal ApparelRenderArea[] ParsedAreas
        {
            get
            {
                if (string.IsNullOrWhiteSpace(areas))
                    return null;

                List<ApparelRenderArea> result = new List<ApparelRenderArea>();
                string[] parts = areas.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string token = parts[i].Trim();
                    if (token.Length == 0)
                        continue;
                    ApparelRenderArea area;
                    if (Enum.TryParse(token, true, out area))
                        result.Add(area);
                }
                return result.ToArray();
            }
        }

        internal bool? BehindForIndex(int index)
        {
            switch (index)
            {
                case 0: return northBehind;
                case 1: return eastBehind;
                case 2: return southBehind;
                case 3: return westBehind;
                default: return null;
            }
        }

        internal int OrderForIndex(int index)
        {
            switch (index)
            {
                case 0: return northOrder;
                case 1: return eastOrder;
                case 2: return southOrder;
                case 3: return westOrder;
                default: return ApparelRenderOrderUtility.Unset;
            }
        }

        internal bool HasAnyValue
        {
            get
            {
                return areas != null || behind.HasValue
                    || northBehind.HasValue || eastBehind.HasValue
                    || southBehind.HasValue || westBehind.HasValue
                    || renderOrder != ApparelRenderOrderUtility.Unset
                    || northOrder != ApparelRenderOrderUtility.Unset
                    || eastOrder != ApparelRenderOrderUtility.Unset
                    || southOrder != ApparelRenderOrderUtility.Unset
                    || westOrder != ApparelRenderOrderUtility.Unset;
            }
        }
    }
}
