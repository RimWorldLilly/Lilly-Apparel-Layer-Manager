using System;
using System.Collections.Generic;
using Verse;
using Lilly.ApparelLayerManager;

// The namespace must match the public XML type name "Lilly.ALM.RenderExtension"
// used in Def Class attributes; Verse resolves DefModExtension types by full name.
namespace Lilly.ALM
{
    /// <summary>
    /// Short-form unified render extension usable on both ThingDef apparel and
    /// ApparelLayerDef. Directional values use flat fields instead of entry lists:
    /// <c>&lt;southBehind&gt;true&lt;/southBehind&gt;</c>,
    /// <c>&lt;southVisible&gt;false&lt;/southVisible&gt;</c>. Omitted fields inherit.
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

        // Common visibility for all facings. Null = inherit (visible unless a layer default hides).
        public bool? visible;

        public bool? northVisible;
        public bool? eastVisible;
        public bool? southVisible;
        public bool? westVisible;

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

        internal bool? VisibleForIndex(int index)
        {
            switch (index)
            {
                case 0: return northVisible;
                case 1: return eastVisible;
                case 2: return southVisible;
                case 3: return westVisible;
                default: return null;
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
                    || westOrder != ApparelRenderOrderUtility.Unset
                    || visible.HasValue
                    || northVisible.HasValue || eastVisible.HasValue
                    || southVisible.HasValue || westVisible.HasValue;
            }
        }
    }
}
