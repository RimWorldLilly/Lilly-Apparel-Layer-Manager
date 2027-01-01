namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Pure precedence rules shared by runtime code and dependency-free regression tests.
    /// </summary>
    internal static class ApparelRenderRuleResolver
    {
        public static bool TryResolveRenderOrder(
            int thingDirectional,
            int thingCommon,
            int layerDirectional,
            int layerCommon,
            out int order)
        {
            if (thingDirectional != ApparelRenderDirectionSettings.UnsetRenderOrder)
            {
                order = ApparelRenderDirectionSettings.ClampRenderOrder(thingDirectional);
                return true;
            }

            if (thingCommon != ApparelRenderDirectionSettings.UnsetRenderOrder)
            {
                order = ApparelRenderDirectionSettings.ClampRenderOrder(thingCommon);
                return true;
            }

            if (layerDirectional != ApparelRenderDirectionSettings.UnsetRenderOrder)
            {
                order = ApparelRenderDirectionSettings.ClampRenderOrder(layerDirectional);
                return true;
            }

            if (layerCommon != ApparelRenderDirectionSettings.UnsetRenderOrder)
            {
                order = ApparelRenderDirectionSettings.ClampRenderOrder(layerCommon);
                return true;
            }

            order = ApparelRenderDirectionSettings.UnsetRenderOrder;
            return false;
        }

        public static bool ResolveBehind(
            bool hasThingExtension,
            bool hasThingDirectionalSettings,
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

                // When a ThingDef declares directional Behind entries, it may opt into
                // inheriting the ApparelLayerDef default for directions it leaves unset.
                if (!(hasThingDirectionalSettings && inheritLayerDefaultsForMissingDirections))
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
