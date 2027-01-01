using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager.Defs;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Runtime
{
    /// <summary>
    /// Resolves layer defaults and optional per-ThingDef overrides, and decides whether
    /// a worn apparel render node is fully covered by a higher draw-order apparel item.
    /// </summary>
    public static class ApparelLayerRenderUtility
    {
        private sealed class ResolvedRule
        {
            public readonly HashSet<ApparelRenderCoverageArea> Areas =
                new HashSet<ApparelRenderCoverageArea>();
            public bool Behind;
        }

        private static readonly Dictionary<ThingDef, ResolvedRule> RuleCache =
            new Dictionary<ThingDef, ResolvedRule>();

        public static bool IsHeadAttachedLayer(ApparelLayerDef layer)
        {
            if (layer == null)
                return false;

            if (layer == ApparelLayerDefOf.Overhead || layer == ApparelLayerDefOf.EyeCover)
                return true;

            ApparelLayerManagerMod mod = ApparelLayerManagerMod.Instance;
            List<string> patterns = mod?.Settings?.HeadLayerPatterns;
            if (patterns == null)
                return IsDefaultHeadLayerName(layer.defName);

            for (int i = 0; i < patterns.Count; i++)
            {
                string pattern = patterns[i];
                if (!string.IsNullOrWhiteSpace(pattern)
                    && GlobMatches(pattern.Trim(), layer.defName))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool IsHeadAttachedLayerForRendering(ApparelLayerDef layer)
        {
            return IsHeadAttachedLayer(layer);
        }

        public static bool IsBehind(Apparel apparel)
        {
            return apparel?.def != null && ResolveRule(apparel.def).Behind;
        }

        public static IReadOnlyCollection<ApparelRenderCoverageArea> GetCoverageAreas(Apparel apparel)
        {
            if (apparel?.def == null)
                return Array.Empty<ApparelRenderCoverageArea>();

            return ResolveRule(apparel.def).Areas;
        }

        /// <summary>
        /// Returns true only when one higher-priority, front-rendered apparel item covers
        /// every semantic area assigned to this apparel. Partial overlap never hides it.
        /// </summary>
        public static bool ShouldSuppress(PawnRenderNode_Apparel node)
        {
            Apparel candidate = node?.apparel;
            Pawn pawn = candidate?.Wearer;
            if (candidate?.def?.apparel == null || pawn?.apparel?.WornApparel == null)
                return false;

            ResolvedRule candidateRule = ResolveRule(candidate.def);
            if (candidateRule.Areas.Count == 0)
                return false;

            ApparelLayerDef candidateLayer = candidate.def.apparel.LastLayer;
            if (candidateLayer == null)
                return false;

            int candidateOrder = candidateLayer.drawOrder;
            List<Apparel> worn = pawn.apparel.WornApparel;

            for (int i = 0; i < worn.Count; i++)
            {
                Apparel other = worn[i];
                if (other == null || ReferenceEquals(other, candidate)
                    || other.def?.apparel == null)
                    continue;

                ApparelLayerDef otherLayer = other.def.apparel.LastLayer;
                if (otherLayer == null || otherLayer.drawOrder <= candidateOrder)
                    continue;

                ResolvedRule otherRule = ResolveRule(other.def);
                if (otherRule.Behind || otherRule.Areas.Count == 0)
                    continue;

                bool fullyCovered = true;
                foreach (ApparelRenderCoverageArea area in candidateRule.Areas)
                {
                    if (!otherRule.Areas.Contains(area))
                    {
                        fullyCovered = false;
                        break;
                    }
                }

                if (fullyCovered)
                    return true;
            }

            return false;
        }

        public static void InvalidateCache()
        {
            RuleCache.Clear();
        }

        private static ResolvedRule ResolveRule(ThingDef def)
        {
            if (def == null)
                return new ResolvedRule();

            if (RuleCache.TryGetValue(def, out ResolvedRule cached))
                return cached;

            ResolvedRule resolved = new ResolvedRule();
            ApparelRenderCoverageExtension extension =
                def.GetModExtension<ApparelRenderCoverageExtension>();

            if (extension != null)
            {
                if (extension.areas != null)
                {
                    for (int i = 0; i < extension.areas.Count; i++)
                        resolved.Areas.Add(extension.areas[i]);
                }

                resolved.Behind = extension.Behind;
            }
            else if (def.apparel?.layers != null)
            {
                ApparelLayerManagerSettings settings =
                    ApparelLayerManagerMod.Instance?.Settings;
                settings?.EnsureDefaults();

                for (int i = 0; i < def.apparel.layers.Count; i++)
                {
                    ApparelLayerDef layer = def.apparel.layers[i];
                    ApparelLayerRenderDefault layerRule =
                        settings?.GetLayerRenderDefault(layer?.defName);
                    if (layerRule == null)
                        continue;

                    for (int j = 0; j < layerRule.Areas.Count; j++)
                        resolved.Areas.Add(layerRule.Areas[j]);
                }

                ApparelLayerDef lastLayer = def.apparel.LastLayer;
                ApparelLayerRenderDefault lastLayerRule =
                    settings?.GetLayerRenderDefault(lastLayer?.defName);
                resolved.Behind = lastLayerRule?.Behind == true;
            }

            RuleCache[def] = resolved;
            return resolved;
        }

        private static bool IsDefaultHeadLayerName(string defName)
        {
            return !string.IsNullOrEmpty(defName)
                && (defName.EndsWith("_Overhead", StringComparison.OrdinalIgnoreCase)
                    || defName.EndsWith("_EyeCover", StringComparison.OrdinalIgnoreCase));
        }

        private static bool GlobMatches(string pattern, string value)
        {
            if (string.IsNullOrEmpty(pattern) || value == null)
                return false;

            int p = 0;
            int v = 0;
            int star = -1;
            int retry = -1;

            while (v < value.Length)
            {
                if (p < pattern.Length
                    && (pattern[p] == '?' || char.ToUpperInvariant(pattern[p]) == char.ToUpperInvariant(value[v])))
                {
                    p++;
                    v++;
                }
                else if (p < pattern.Length && pattern[p] == '*')
                {
                    star = p++;
                    retry = v;
                }
                else if (star >= 0)
                {
                    p = star + 1;
                    v = ++retry;
                }
                else
                {
                    return false;
                }
            }

            while (p < pattern.Length && pattern[p] == '*')
                p++;

            return p == pattern.Length;
        }
    }
}
