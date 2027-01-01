using System;
using System.Collections.Generic;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager
{
    /// <summary>
    /// Public helpers for classifying apparel layers attached to a pawn's head render center.
    /// </summary>
    public static class ApparelLayerRenderUtility
    {
        private static readonly string[] FallbackPatterns =
        {
            "*_Overhead",
            "*_EyeCover",
            "*_Earrings",
            "*_Halo"
        };

        /// <summary>
        /// Returns true for vanilla Overhead/EyeCover and custom layers matching the
        /// patterns currently configured in Lilly Apparel Layer Manager.
        /// </summary>
        public static bool IsHeadAttachedLayer(ApparelLayerDef layer)
        {
            if (layer == null)
                return false;

            if (layer == ApparelLayerDefOf.Overhead || layer == ApparelLayerDefOf.EyeCover)
                return true;

            return IsHeadAttachedLayerDefName(layer.defName);
        }

        /// <summary>
        /// Name-based form of IsHeadAttachedLayer. Vanilla DefNames are always recognized.
        /// </summary>
        public static bool IsHeadAttachedLayerDefName(string defName)
        {
            if (string.IsNullOrEmpty(defName))
                return false;

            if (string.Equals(defName, "Overhead", StringComparison.OrdinalIgnoreCase)
                || string.Equals(defName, "EyeCover", StringComparison.OrdinalIgnoreCase))
                return true;

            ApparelLayerManagerMod manager = ApparelLayerManagerMod.Instance;
            List<string> patterns = manager?.Settings?.HeadAttachedLayerPatterns;
            if (patterns == null)
            {
                for (int i = 0; i < FallbackPatterns.Length; i++)
                    if (MatchesPattern(defName, FallbackPatterns[i]))
                        return true;
                return false;
            }

            for (int i = 0; i < patterns.Count; i++)
            {
                if (MatchesPattern(defName, patterns[i]))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Case-insensitive glob matching against the entire input value.
        /// '*' matches zero or more characters; '?' matches exactly one character.
        /// </summary>
        public static bool MatchesPattern(string value, string pattern)
        {
            return ApparelLayerPatternMatcher.Matches(value, pattern);
        }
    }
}