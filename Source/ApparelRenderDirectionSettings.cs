using System.Collections.Generic;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Shared XML records for direction-specific apparel rendering. Rot4 order is
    /// North, East, South, West, matching Rot4.AsInt.
    /// </summary>
    public static class ApparelRenderDirectionSettings
    {
        public const int UnsetRenderOrder = int.MinValue;
        public const int MinimumRenderOrder = 0;
        public const int MaximumRenderOrder = 100;

        public static int RotationIndex(Rot4 rotation)
        {
            int index = rotation.AsInt;
            return index >= 0 && index < 4 ? index : -1;
        }

        public static int ClampRenderOrder(int order)
        {
            if (order < MinimumRenderOrder)
                return MinimumRenderOrder;
            if (order > MaximumRenderOrder)
                return MaximumRenderOrder;
            return order;
        }

        public static bool HasAnyEntry<T>(IList<T> entries) where T : class
        {
            if (entries == null)
                return false;

            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null)
                    return true;

            return false;
        }

        public static bool TryGetRenderOrder(
            IList<ApparelRenderOrderByRotation> entries,
            Rot4 facing,
            out int order)
        {
            order = UnsetRenderOrder;
            int index = RotationIndex(facing);
            if (index < 0 || entries == null)
                return false;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                ApparelRenderOrderByRotation entry = entries[i];
                if (entry == null || RotationIndex(entry.rotation) != index
                    || entry.order == UnsetRenderOrder)
                    continue;

                order = ClampRenderOrder(entry.order);
                return true;
            }

            return false;
        }

        public static bool TryGetBehind(
            IList<ApparelRenderBehindByRotation> entries,
            Rot4 facing,
            out bool behind)
        {
            behind = false;
            int index = RotationIndex(facing);
            if (index < 0 || entries == null)
                return false;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                ApparelRenderBehindByRotation entry = entries[i];
                if (entry == null || RotationIndex(entry.rotation) != index)
                    continue;

                behind = entry.behind;
                return true;
            }

            return false;
        }

        public static bool TryGetVisibility(
            IList<ApparelRenderVisibilityByRotation> entries,
            Rot4 facing,
            out bool visible)
        {
            visible = true;
            int index = RotationIndex(facing);
            if (index < 0 || entries == null)
                return false;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                ApparelRenderVisibilityByRotation entry = entries[i];
                if (entry == null || RotationIndex(entry.rotation) != index)
                    continue;

                visible = entry.visible;
                return true;
            }

            return false;
        }

        internal static void CopyRenderOrders(
            IList<ApparelRenderOrderByRotation> entries,
            int[] destination)
        {
            if (entries == null || destination == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                ApparelRenderOrderByRotation entry = entries[i];
                if (entry == null || entry.order == UnsetRenderOrder)
                    continue;

                int index = RotationIndex(entry.rotation);
                if (index >= 0 && index < destination.Length)
                    destination[index] = ClampRenderOrder(entry.order);
            }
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

        internal static void CopyVisibilityValues(
            IList<ApparelRenderVisibilityByRotation> entries,
            bool[] hasValue,
            bool[] values)
        {
            if (entries == null || hasValue == null || values == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                ApparelRenderVisibilityByRotation entry = entries[i];
                if (entry == null)
                    continue;

                int index = RotationIndex(entry.rotation);
                if (index < 0 || index >= values.Length || index >= hasValue.Length)
                    continue;

                hasValue[index] = true;
                values[index] = entry.visible;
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
            order = UnsetRenderOrder;
            int index = RotationIndex(facing);
            if (index < 0 || values == null || index >= values.Length
                || values[index] == UnsetRenderOrder)
                return false;

            order = values[index];
            return true;
        }
    }

    public sealed class ApparelRenderOrderByRotation
    {
        public Rot4 rotation = Rot4.North;
        public int order = ApparelRenderDirectionSettings.UnsetRenderOrder;
    }

    public sealed class ApparelRenderBehindByRotation
    {
        public Rot4 rotation = Rot4.North;
        public bool behind;
    }

    public sealed class ApparelRenderVisibilityByRotation
    {
        public Rot4 rotation = Rot4.North;
        public bool visible = true;
    }
}
