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
            "*_EyeCover"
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
            if (value == null || string.IsNullOrEmpty(pattern))
                return false;

            int valueIndex = 0;
            int patternIndex = 0;
            int lastStarIndex = -1;
            int lastStarValueIndex = -1;

            while (valueIndex < value.Length)
            {
                if (patternIndex < pattern.Length
                    && (pattern[patternIndex] == '?'
                        || CharactersEqualIgnoreCase(value[valueIndex], pattern[patternIndex])))
                {
                    valueIndex++;
                    patternIndex++;
                    continue;
                }

                if (patternIndex < pattern.Length && pattern[patternIndex] == '*')
                {
                    lastStarIndex = patternIndex;
                    patternIndex++;
                    lastStarValueIndex = valueIndex;
                    continue;
                }

                if (lastStarIndex >= 0)
                {
                    patternIndex = lastStarIndex + 1;
                    lastStarValueIndex++;
                    valueIndex = lastStarValueIndex;
                    continue;
                }

                return false;
            }

            while (patternIndex < pattern.Length && pattern[patternIndex] == '*')
                patternIndex++;

            return patternIndex == pattern.Length;
        }

        private static bool CharactersEqualIgnoreCase(char left, char right)
        {
            return char.ToUpperInvariant(left) == char.ToUpperInvariant(right);
        }
    }
}