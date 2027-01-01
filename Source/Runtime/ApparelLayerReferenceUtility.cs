using System.Collections.Generic;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Resolves the last usable layer without assuming every saved cross-reference
    /// still resolves after another mod is changed, updated, or removed.
    /// </summary>
    internal static class ApparelLayerReferenceUtility
    {
        public static T FindLastNonNull<T>(IList<T> values) where T : class
        {
            if (values == null)
                return null;

            for (int i = values.Count - 1; i >= 0; i--)
            {
                T value = values[i];
                if (value != null)
                    return value;
            }

            return null;
        }
    }
}