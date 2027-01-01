namespace Lilly.ApparelLayerManager
{
    internal enum ApparelRenderCoverageSource
    {
        ThingDef,
        LayerDefaults,
        AllAreas
    }

    /// <summary>
    /// Selects the source of semantic coverage areas.
    /// A present ThingDef extension with omitted areas inherits layer defaults;
    /// only a missing extension can opt into the global all-areas fallback.
    /// </summary>
    internal static class ApparelRenderCoverageSourceResolver
    {
        public static ApparelRenderCoverageSource Resolve(
            bool hasThingExtension,
            bool hasThingAreas,
            bool treatMissingExtensionAsAllAreas)
        {
            if (hasThingExtension && hasThingAreas)
                return ApparelRenderCoverageSource.ThingDef;
            if (!hasThingExtension && treatMissingExtensionAsAllAreas)
                return ApparelRenderCoverageSource.AllAreas;
            return ApparelRenderCoverageSource.LayerDefaults;
        }
    }
}
