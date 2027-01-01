using System;
using System.Collections.Generic;

namespace Lilly.ApparelLayerManager
{
    internal static class ApparelLayerDefaultSourceResolver
    {
        // An empty user area list is treated as "not configured" and falls back to the
        // Def-provided areas. Older settings could contain generated empty entries
        // (for example an empty Belt override) that silently disabled a layer; the
        // user's common Behind choice is still preserved when such an entry exists.
        public static bool TryResolve(
            bool hasUserOverride,
            IList<ApparelRenderArea> userAreas,
            bool userBehind,
            bool hasDefExtension,
            IList<ApparelRenderArea> extensionAreas,
            bool extensionBehind,
            out ApparelRenderArea[] areas,
            out bool behind)
        {
            if (hasUserOverride)
            {
                ApparelRenderArea[] normalizedUserAreas = Normalize(userAreas);
                areas = normalizedUserAreas.Length > 0
                    ? normalizedUserAreas
                    : hasDefExtension ? Normalize(extensionAreas) : normalizedUserAreas;
                behind = userBehind;
                return true;
            }
            if (hasDefExtension)
            {
                areas = Normalize(extensionAreas);
                behind = extensionBehind;
                return true;
            }
            areas = Array.Empty<ApparelRenderArea>();
            behind = false;
            return false;
        }

        private static ApparelRenderArea[] Normalize(IList<ApparelRenderArea> source)
        {
            if (source == null || source.Count == 0)
                return Array.Empty<ApparelRenderArea>();
            List<ApparelRenderArea> result = new List<ApparelRenderArea>();
            for (int i = 0; i < source.Count; i++)
            {
                ApparelRenderArea area = source[i];
                if (Enum.IsDefined(typeof(ApparelRenderArea), area) && !result.Contains(area))
                    result.Add(area);
            }
            return result.ToArray();
        }
    }
}
