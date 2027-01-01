using System.Collections.Generic;

namespace Lilly.ApparelLayerManager
{
    /// <summary>Pure semantic-area set operations shared by the resolver and occlusion filter.</summary>
    internal static class ApparelRenderAreaSetUtility
    {
        public static bool IsAreaForRenderCenter(ApparelRenderArea area, bool headRenderCenter)
        {
            switch (area)
            {
                case ApparelRenderArea.Eyes:
                case ApparelRenderArea.Ears:
                case ApparelRenderArea.HeadTop:
                    return headRenderCenter;

                case ApparelRenderArea.TorsoUpper:
                case ApparelRenderArea.TorsoLower:
                case ApparelRenderArea.ChestAccessory:
                case ApparelRenderArea.WaistAccessory:
                case ApparelRenderArea.BackAccessory:
                    return !headRenderCenter;

                default:
                    return false;
            }
        }

        public static bool CoversEveryArea(
            ICollection<ApparelRenderArea> coveringAreas,
            ICollection<ApparelRenderArea> coveredAreas)
        {
            if (coveringAreas == null || coveredAreas == null
                || coveringAreas.Count == 0 || coveredAreas.Count == 0)
                return false;

            foreach (ApparelRenderArea area in coveredAreas)
            {
                if (!coveringAreas.Contains(area))
                    return false;
            }

            return true;
        }
    }
}
