namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Pure precedence rules shared by runtime code and dependency-free regression tests.
    /// </summary>
    internal static class ApparelRenderRuleResolver
    {
        public static int ResolveLayerFacingIndex(
            int facingIndex,
            bool flipHead,
            bool workerUsesOppositeFacing)
        {
            if (facingIndex < 0 || facingIndex > 3)
                return facingIndex;
            if (!flipHead || !workerUsesOppositeFacing)
                return facingIndex;
            return (facingIndex + 2) % 4;
        }

        public static bool TryResolveRenderOrder(
            int thingDirectional,
            int thingCommon,
            int layerDirectional,
            int layerCommon,
            out int order)
        {
            if (thingDirectional != ApparelRenderOrderUtility.Unset)
            {
                order = ApparelRenderOrderUtility.Clamp(thingDirectional);
                return true;
            }

            if (thingCommon != ApparelRenderOrderUtility.Unset)
            {
                order = ApparelRenderOrderUtility.Clamp(thingCommon);
                return true;
            }

            if (layerDirectional != ApparelRenderOrderUtility.Unset)
            {
                order = ApparelRenderOrderUtility.Clamp(layerDirectional);
                return true;
            }

            if (layerCommon != ApparelRenderOrderUtility.Unset)
            {
                order = ApparelRenderOrderUtility.Clamp(layerCommon);
                return true;
            }

            order = ApparelRenderOrderUtility.Unset;
            return false;
        }

        // Precedence, most specific first: ThingDef directional, layer directional,
        // ThingDef common, then (extension-less apparel only) layer common. A
        // directional layer default therefore applies to facings the ThingDef does
        // not declare, without requiring the legacy opt-in flag; the flag parameter
        // is retained for source compatibility and no longer changes the result.
        public static bool ResolveBehind(
            bool hasThingExtension,
            bool hasThingDirectionalOverride,
            bool thingDirectionalBehind,
            bool inheritLayerDefaultsForMissingDirections,
            bool thingBehind,
            bool hasLayerDirectionalOverride,
            bool layerDirectionalBehind,
            bool hasLayerDefault,
            bool layerBehind)
        {
            if (hasThingExtension)
            {
                if (hasThingDirectionalOverride)
                    return thingDirectionalBehind;

                if (hasLayerDirectionalOverride)
                    return layerDirectionalBehind;
                return thingBehind;
            }

            if (hasLayerDirectionalOverride)
                return layerDirectionalBehind;

            return hasLayerDefault && layerBehind;
        }

        public static bool ResolveVisibility(
            bool hasThingDirectionalOverride,
            bool thingVisible,
            bool hasLayerDirectionalOverride,
            bool layerVisible)
        {
            if (hasThingDirectionalOverride)
                return thingVisible;
            if (hasLayerDirectionalOverride)
                return layerVisible;
            return true;
        }
    }
}
