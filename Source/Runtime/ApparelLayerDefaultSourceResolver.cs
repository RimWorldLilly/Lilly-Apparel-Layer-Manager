using System;
using System.Collections.Generic;

namespace Lilly.ApparelLayerManager
{
    internal static class ApparelLayerDefaultSourceResolver
    {
        public static bool TryResolve(
            bool hasUserOverride,
            IList<ApparelRenderArea> userAreas,
            bool userBehind,
            bool hasDefExtension,
            IList<ApparelRenderArea> extensionAreas,
            bool extensionBehind,
            bool hasBuiltInDefault,
            IList<ApparelRenderArea> builtInAreas,
            bool builtInBehind,
            out ApparelRenderArea[] areas,
            out bool behind)
        {
            if (hasUserOverride)
            {
                areas = Normalize(userAreas);
                behind = userBehind;
                return true;
            }
            if (hasDefExtension)
            {
                areas = Normalize(extensionAreas);
                behind = extensionBehind;
                return true;
            }
            if (hasBuiltInDefault)
            {
                areas = Normalize(builtInAreas);
                behind = builtInBehind;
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
