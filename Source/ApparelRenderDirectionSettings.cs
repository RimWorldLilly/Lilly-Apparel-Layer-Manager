using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Shared direction helpers for apparel rendering. Rot4 order is
    /// North, East, South, West, matching Rot4.AsInt.
    /// </summary>
    public static class ApparelRenderDirectionSettings
    {
        public static int RotationIndex(Rot4 rotation)
        {
            int index = rotation.AsInt;
            return index >= 0 && index < 4 ? index : -1;
        }

        internal static void CopyBehindValues(
            IList<ApparelRenderBehindByRotation> entries,
            bool[] hasValue,
            bool[] values)
        {
            if (entries == null || hasValue == null || values == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                ApparelRenderBehindByRotation entry = entries[i];
                if (entry == null)
                    continue;

                int index = RotationIndex(entry.rotation);
                if (index < 0 || index >= values.Length || index >= hasValue.Length)
                    continue;

                hasValue[index] = true;
                values[index] = entry.behind;
            }
        }

        internal static bool TryGetDirectionValue(
            bool[] hasValue,
            bool[] values,
            Rot4 facing,
            out bool value)
        {
            value = false;
            int index = RotationIndex(facing);
            if (index < 0 || hasValue == null || values == null
                || index >= hasValue.Length || index >= values.Length
                || !hasValue[index])
                return false;

            value = values[index];
            return true;
        }

        internal static bool TryGetDirectionOrder(
            int[] values,
            Rot4 facing,
            out int order)
        {
            order = ApparelRenderOrderUtility.Unset;
            int index = RotationIndex(facing);
            if (index < 0 || values == null || index >= values.Length
                || values[index] == ApparelRenderOrderUtility.Unset)
                return false;

            order = values[index];
            return true;
        }
    }

    // Settings persistence record for user-configured directional Behind values.
    // (Modder-facing XML uses the flat fields on RenderExtension instead.)
    public sealed class ApparelRenderBehindByRotation : IExposable
    {
        public Rot4 rotation = Rot4.North;
        public bool behind;

        public void ExposeData()
        {
            Scribe_Values.Look(ref rotation, "rotation", Rot4.North);
            Scribe_Values.Look(ref behind, "behind", false);
        }
    }
}
