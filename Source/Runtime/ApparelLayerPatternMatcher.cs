using System;

namespace Lilly.ApparelLayerManager
{
    /// <summary>Dependency-free, case-insensitive glob matching for apparel layer DefNames.</summary>
    internal static class ApparelLayerPatternMatcher
    {
        public static bool Matches(string value, string pattern)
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
