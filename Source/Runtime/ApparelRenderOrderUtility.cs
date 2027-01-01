namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Dependency-free render order constants and normalization shared by runtime and tests.
    /// Higher values represent layers drawn closer to the front of the pawn.
    /// </summary>
    public static class ApparelRenderOrderUtility
    {
        public const int Unset = int.MinValue;
        public const int Minimum = 0;
        public const int Maximum = 100;

        public static int Clamp(int order)
        {
            if (order < Minimum)
                return Minimum;
            if (order > Maximum)
                return Maximum;
            return order;
        }
    }
}
