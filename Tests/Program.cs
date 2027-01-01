using System;
using System.Collections.Generic;
using Lilly.ApparelLayerManager;

namespace Lilly.ApparelLayerManager.Tests
{
    internal static class Program
    {
        private static int failures;

        private static int Main()
        {
            TestGlobMatching();
            TestCoverageContainment();
            TestRenderCenterClassification();

            if (failures > 0)
            {
                Console.Error.WriteLine("Regression tests failed: " + failures);
                return 1;
            }

            Console.WriteLine("Pure logic regression tests passed.");
            return 0;
        }

        private static void TestGlobMatching()
        {
            Expect(ApparelLayerPatternMatcher.Matches("LillyClothes_Layer_Overhead", "*_Overhead"), "custom Overhead suffix");
            Expect(ApparelLayerPatternMatcher.Matches("LillyClothes_Layer_EyeCover", "*_EyeCover"), "custom EyeCover suffix");
            Expect(ApparelLayerPatternMatcher.Matches("X_Overhead", "*_Overhead"), "star matches one or more characters");
            Expect(ApparelLayerPatternMatcher.Matches("_Overhead", "*_Overhead"), "star matches zero characters");
            Expect(ApparelLayerPatternMatcher.Matches("A_7", "A_?"), "question mark matches one character");
            Expect(!ApparelLayerPatternMatcher.Matches("A_", "A_?"), "question mark rejects zero characters");
            Expect(!ApparelLayerPatternMatcher.Matches("A_77", "A_?"), "question mark rejects multiple characters");
            Expect(ApparelLayerPatternMatcher.Matches("a_overhead", "A_*"), "matching is case-insensitive");
            Expect(ApparelLayerPatternMatcher.Matches("", "*"), "star may match an empty value");
            Expect(!ApparelLayerPatternMatcher.Matches("A_OverheadExtra", "*_Overhead"), "matching uses the full input");
            Expect(!ApparelLayerPatternMatcher.Matches("A_Overhead", "A_OverheadX"), "pattern cannot match a shorter input");
            Expect(!ApparelLayerPatternMatcher.Matches("A_Overhead", string.Empty), "empty pattern never matches");
            Expect(!ApparelLayerPatternMatcher.Matches(null, "*"), "null input never matches");
        }

        private static void TestCoverageContainment()
        {
            HashSet<ApparelRenderArea> source = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper,
                ApparelRenderArea.TorsoLower,
                ApparelRenderArea.BackAccessory
            };
            HashSet<ApparelRenderArea> exact = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper,
                ApparelRenderArea.TorsoLower,
                ApparelRenderArea.BackAccessory
            };
            HashSet<ApparelRenderArea> subset = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper,
                ApparelRenderArea.TorsoLower
            };
            HashSet<ApparelRenderArea> partial = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper,
                ApparelRenderArea.WaistAccessory
            };
            HashSet<ApparelRenderArea> empty = new HashSet<ApparelRenderArea>();

            Expect(ApparelRenderAreaSetUtility.CoversEveryArea(source, exact), "exact sets are fully covered");
            Expect(ApparelRenderAreaSetUtility.CoversEveryArea(source, subset), "source superset covers target");
            Expect(!ApparelRenderAreaSetUtility.CoversEveryArea(source, partial), "partial overlap is not full coverage");
            Expect(!ApparelRenderAreaSetUtility.CoversEveryArea(source, empty), "empty target is not occluded");
            Expect(!ApparelRenderAreaSetUtility.CoversEveryArea(empty, subset), "empty source cannot occlude");
            Expect(!ApparelRenderAreaSetUtility.CoversEveryArea(null, subset), "null source is rejected");
        }

        private static void TestRenderCenterClassification()
        {
            Expect(ApparelRenderAreaSetUtility.IsAreaForRenderCenter(ApparelRenderArea.Eyes, true), "Eyes belongs to Head");
            Expect(ApparelRenderAreaSetUtility.IsAreaForRenderCenter(ApparelRenderArea.HeadTop, true), "HeadTop belongs to Head");
            Expect(!ApparelRenderAreaSetUtility.IsAreaForRenderCenter(ApparelRenderArea.Ears, false), "Ears does not belong to Body");
            Expect(ApparelRenderAreaSetUtility.IsAreaForRenderCenter(ApparelRenderArea.BackAccessory, false), "BackAccessory belongs to Body");
            Expect(!ApparelRenderAreaSetUtility.IsAreaForRenderCenter(ApparelRenderArea.BackAccessory, true), "BackAccessory does not belong to Head");
            Expect(!ApparelRenderAreaSetUtility.IsAreaForRenderCenter((ApparelRenderArea)999, true), "unknown enum values are rejected");
        }

        private static void Expect(bool condition, string description)
        {
            if (condition)
                return;

            failures++;
            Console.Error.WriteLine("FAIL: " + description);
        }
    }
}
