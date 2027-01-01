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
            TestCoverageSourceResolution();
            TestLayerDefaultSourceResolution();
            TestCoverageContainment();
            TestRenderCenterClassification();
            TestApparelRenderNodeOcclusion();
            TestDirectionalRenderRules();
            TestLayerFacingResolution();
            TestLastNonNullLayerReference();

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
            Expect(ApparelLayerPatternMatcher.Matches("LillyClothes_Layer_Earrings", "*_Earrings"), "custom Earrings suffix");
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

        private static void TestCoverageSourceResolution()
        {
            Expect(ApparelRenderCoverageSourceResolver.Resolve(true, true, true)
                == ApparelRenderCoverageSource.ThingDef,
                "explicit ThingDef areas override layer defaults and the global fallback");
            Expect(ApparelRenderCoverageSourceResolver.Resolve(true, false, true)
                == ApparelRenderCoverageSource.LayerDefaults,
                "omitted ThingDef areas inherit layer defaults even when the global fallback is enabled");
            Expect(ApparelRenderCoverageSourceResolver.Resolve(false, false, true)
                == ApparelRenderCoverageSource.AllAreas,
                "the global all-area option applies when the ThingDef extension is absent");
            Expect(ApparelRenderCoverageSourceResolver.Resolve(false, false, false)
                == ApparelRenderCoverageSource.LayerDefaults,
                "extension-less apparel uses layer defaults when the global option is disabled");
        }

        private static void TestLayerDefaultSourceResolution()
        {
            ApparelRenderArea[] areas;
            bool behind;
            Expect(ApparelLayerDefaultSourceResolver.TryResolve(
                true, new[] { ApparelRenderArea.TorsoUpper }, true,
                true, new[] { ApparelRenderArea.BackAccessory }, false,
                out areas, out behind)
                && areas.Length == 1 && areas[0] == ApparelRenderArea.TorsoUpper && behind,
                "user layer overrides take priority over Def defaults");

            Expect(ApparelLayerDefaultSourceResolver.TryResolve(
                false, null, false,
                true, new[] { ApparelRenderArea.BackAccessory }, true,
                out areas, out behind)
                && areas.Length == 1 && areas[0] == ApparelRenderArea.BackAccessory && behind,
                "ApparelLayerDef extension supplies the layer default");

            Expect(ApparelLayerDefaultSourceResolver.TryResolve(
                true, Array.Empty<ApparelRenderArea>(), false,
                true, new[] { ApparelRenderArea.BackAccessory }, true,
                out areas, out behind)
                && areas.Length == 1 && areas[0] == ApparelRenderArea.BackAccessory && !behind,
                "an empty user override falls back to the Def-provided areas but keeps the user Behind choice");

            Expect(!ApparelLayerDefaultSourceResolver.TryResolve(
                false, null, false, false, null, false,
                out areas, out behind)
                && areas.Length == 0 && !behind,
                "an unconfigured layer has no default");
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


        private static void TestApparelRenderNodeOcclusion()
        {
            HashSet<ApparelRenderArea> coatAreas = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper,
                ApparelRenderArea.TorsoLower
            };
            HashSet<ApparelRenderArea> outerAreas = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper,
                ApparelRenderArea.TorsoLower
            };
            HashSet<ApparelRenderArea> upperOnly = new HashSet<ApparelRenderArea>
            {
                ApparelRenderArea.TorsoUpper
            };

            Expect(ApparelRenderOcclusionResolver.ShouldSuppress(
                349f, false, ApparelRenderCenter.Body, coatAreas,
                299f, ApparelRenderCenter.Body, outerAreas),
                "Lilly Clothes Coat (349) suppresses Outer (299) when both cover the torso");

            Expect(!ApparelRenderOcclusionResolver.ShouldSuppress(
                299f, false, ApparelRenderCenter.Body, outerAreas,
                349f, ApparelRenderCenter.Body, coatAreas),
                "lower draw order does not suppress a higher draw order apparel");

            Expect(!ApparelRenderOcclusionResolver.ShouldSuppress(
                349f, false, ApparelRenderCenter.Body, coatAreas,
                349f, ApparelRenderCenter.Body, outerAreas),
                "equal render depth does not suppress either apparel");

            Expect(!ApparelRenderOcclusionResolver.ShouldSuppress(
                349f, false, ApparelRenderCenter.Head, coatAreas,
                299f, ApparelRenderCenter.Body, outerAreas),
                "Head and Body render nodes never suppress each other");

            Expect(!ApparelRenderOcclusionResolver.ShouldSuppress(
                349f, true, ApparelRenderCenter.Body, coatAreas,
                299f, ApparelRenderCenter.Body, outerAreas),
                "Behind apparel cannot become an occlusion source");

            Expect(ApparelRenderOcclusionResolver.ShouldSuppress(
                349f, false, ApparelRenderCenter.Body, coatAreas,
                299f, ApparelRenderCenter.Body, upperOnly),
                "full torso coverage suppresses a target that covers only the upper torso");

            Expect(!ApparelRenderOcclusionResolver.ShouldSuppress(
                349f, false, ApparelRenderCenter.Body, upperOnly,
                299f, ApparelRenderCenter.Body, coatAreas),
                "partial torso coverage does not suppress a full-body apparel");

            ApparelRenderCenter center;
            Expect(ApparelRenderOcclusionResolver.TryResolveRenderCenter(
                true, false, false, true, out center)
                && center == ApparelRenderCenter.Head,
                "explicit Head parent tag takes precedence over a Body worker");

            Expect(ApparelRenderOcclusionResolver.TryResolveRenderCenter(
                false, false, true, false, out center)
                && center == ApparelRenderCenter.Head,
                "missing parent tag falls back to the Head apparel worker");

            Expect(ApparelRenderOcclusionResolver.TryResolveRenderCenter(
                false, false, false, true, out center)
                && center == ApparelRenderCenter.Body,
                "missing parent tag falls back to the Body apparel worker");

            Expect(!ApparelRenderOcclusionResolver.TryResolveRenderCenter(
                false, false, false, false, out center),
                "unknown parent tag and worker do not guess a render center");
        }

        private static void TestDirectionalRenderRules()
        {
            int unset = ApparelRenderOrderUtility.Unset;
            int order;

            Expect(ApparelRenderRuleResolver.TryResolveRenderOrder(80, 70, 60, 50, out order)
                && order == 80, "ThingDef directional render order has highest priority");
            Expect(ApparelRenderRuleResolver.TryResolveRenderOrder(unset, 70, 60, 50, out order)
                && order == 70, "ThingDef common render order overrides layer defaults");
            Expect(ApparelRenderRuleResolver.TryResolveRenderOrder(unset, unset, 60, 50, out order)
                && order == 60, "layer directional render order overrides its common default");
            Expect(ApparelRenderRuleResolver.TryResolveRenderOrder(unset, unset, unset, 50, out order)
                && order == 50, "layer common render order is the last configured fallback");
            Expect(!ApparelRenderRuleResolver.TryResolveRenderOrder(unset, unset, unset, unset, out order)
                && order == unset, "no render order keeps vanilla ordering");
            Expect(ApparelRenderRuleResolver.TryResolveRenderOrder(120, unset, unset, unset, out order)
                && order == 100, "render order is clamped to the supported layer range");
            Expect(ApparelRenderRuleResolver.TryResolveRenderOrder(-5, unset, unset, unset, out order)
                && order == 0, "negative render order is clamped to the supported layer range");

            Expect(!ApparelRenderRuleResolver.ResolveBehind(
                true, true, false, true, true, true, true, true, true),
                "ThingDef directional false explicitly overrides layer Behind true");
            Expect(!ApparelRenderRuleResolver.ResolveBehind(
                true, false, false, false, false, false, false, false, false),
                "no directional source falls back to the ThingDef common value");
            Expect(ApparelRenderRuleResolver.ResolveBehind(
                true, false, false, true, false, true, true, true, false),
                "unconfigured ThingDef direction can inherit layer directional Behind");
            Expect(ApparelRenderRuleResolver.ResolveBehind(
                true, false, false, false, false, true, true, true, true),
                "layer directional Behind applies even without the legacy opt-in flag");
            Expect(ApparelRenderRuleResolver.ResolveBehind(
                false, false, false, false, false, false, false, true, true),
                "extension-less common layer Behind applies when no directional source declares a value");
            Expect(ApparelRenderRuleResolver.ResolveBehind(
                false, false, false, false, true, true, true, true, false),
                "layer directional Behind applies when ThingDef has no extension");
            Expect(!ApparelRenderRuleResolver.ResolveBehind(
                false, false, false, false, false, false, false, false, false),
                "Behind defaults to false when no source declares a value");

            Expect(!ApparelRenderRuleResolver.ResolveVisibility(true, false, true, true),
                "ThingDef directional visibility overrides layer visibility");
            Expect(!ApparelRenderRuleResolver.ResolveVisibility(false, true, true, false),
                "layer directional visibility is inherited when ThingDef has no entry");
            Expect(ApparelRenderRuleResolver.ResolveVisibility(false, false, false, false),
                "visibility defaults to true when no source declares a value");
        }

        private static void TestLayerFacingResolution()
        {
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(0, false, true) == 0,
                "normal north-facing render keeps North");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(0, true, false) == 0,
                "flipHead does not change workers that keep their original facing");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(0, true, true) == 2,
                "workers using the opposite facing resolve North to South when the head flips");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(1, true, true) == 3,
                "workers using the opposite facing resolve East to West when the head flips");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(2, true, true) == 0,
                "workers using the opposite facing resolve South to North when the head flips");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(3, true, true) == 1,
                "workers using the opposite facing resolve West to East when the head flips");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(-1, true, true) == -1,
                "invalid facing indices remain unchanged");
            Expect(ApparelRenderRuleResolver.ResolveLayerFacingIndex(4, true, true) == 4,
                "out-of-range facing indices remain unchanged");
        }

        private sealed class TestLayerReference
        {
            public readonly string Name;
            public TestLayerReference(string name) { Name = name; }
        }

        private static void TestLastNonNullLayerReference()
        {
            TestLayerReference first = new TestLayerReference("first");
            TestLayerReference last = new TestLayerReference("last");

            Expect(ReferenceEquals(
                ApparelLayerReferenceUtility.FindLastNonNull(
                    new TestLayerReference[] { first, last }),
                last),
                "last non-null layer is selected when all references resolve");

            Expect(ReferenceEquals(
                ApparelLayerReferenceUtility.FindLastNonNull(
                    new TestLayerReference[] { first, null }),
                first),
                "an unresolved final layer falls back to the preceding valid layer");

            Expect(ApparelLayerReferenceUtility.FindLastNonNull(
                new TestLayerReference[] { null, null }) == null,
                "all unresolved layer references return no layer");

            Expect(ApparelLayerReferenceUtility.FindLastNonNull(
                new TestLayerReference[0]) == null,
                "an empty layer list returns no layer");

            Expect(ApparelLayerReferenceUtility.FindLastNonNull<TestLayerReference>(null) == null,
                "a null layer list returns no layer");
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
