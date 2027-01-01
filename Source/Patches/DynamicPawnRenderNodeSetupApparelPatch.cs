using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Routes custom head-attached ApparelLayerDefs through the Manager's configurable
    /// glob classifier while preserving vanilla Overhead/EyeCover behavior.
    /// </summary>
    [HarmonyPatch]
    [HarmonyAfter("Lilly.Framework")]
    internal static class DynamicPawnRenderNodeSetupApparelPatch
    {
        private const string FrameworkUtilityType =
            "Lilly.Framework.Application.EquipmentApparelLayerUtility";
        private const string FrameworkPredicateName = "IsHeadAttachedLayerForRendering";

        private static readonly FieldInfo OverheadField =
            AccessTools.Field(typeof(ApparelLayerDefOf), nameof(ApparelLayerDefOf.Overhead));
        private static readonly FieldInfo EyeCoverField =
            AccessTools.Field(typeof(ApparelLayerDefOf), nameof(ApparelLayerDefOf.EyeCover));
        private static readonly MethodInfo ManagerPredicate =
            AccessTools.Method(typeof(ApparelLayerRenderUtility),
                nameof(ApparelLayerRenderUtility.IsHeadAttachedLayer));

        private static MethodBase TargetMethod()
        {
            MethodInfo processApparel = AccessTools.Method(
                typeof(DynamicPawnRenderNodeSetup_Apparel), "ProcessApparel");
            return processApparel != null
                ? AccessTools.EnumeratorMoveNext(processApparel)
                : null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            if (ManagerPredicate == null || OverheadField == null || EyeCoverField == null)
            {
                Log.Warning("[Lilly Apparel Layer Manager] Required render patch members were not found. "
                    + "Vanilla apparel head-layer classification was preserved.");
                return codes;
            }

            if (TryReplaceFrameworkPredicate(codes))
            {
                Log.Message("[Lilly Apparel Layer Manager] Replaced the Lilly Framework head-layer predicate "
                    + "with the Manager's configurable classifier.");
                return codes;
            }

            if (TryReplaceVanillaComparison(codes))
            {
                Log.Message("[Lilly Apparel Layer Manager] Extended vanilla Overhead/EyeCover classification "
                    + "with the Manager's configurable head-layer patterns.");
                return codes;
            }

            Log.Warning("[Lilly Apparel Layer Manager] Could not locate the expected "
                + "ProcessApparel head-layer IL pattern. Original instructions were preserved; "
                + "custom head-layer patterns may not affect rendering.");
            return codes;
        }

        private static bool TryReplaceFrameworkPredicate(List<CodeInstruction> codes)
        {
            for (int i = 0; i < codes.Count; i++)
            {
                MethodInfo called = codes[i].operand as MethodInfo;
                if (called == null || called.DeclaringType == null)
                    continue;
                if (called.DeclaringType.FullName == FrameworkUtilityType
                    && called.Name == FrameworkPredicateName)
                {
                    codes[i].operand = ManagerPredicate;
                    return true;
                }
            }
            return false;
        }

        private static bool TryReplaceVanillaComparison(List<CodeInstruction> codes)
        {
            // IL variant A: direct equality branch followed by the EyeCover comparison.
            for (int i = 0; i + 8 < codes.Count; i++)
            {
                if (!IsLdloc(codes[i].opcode) || !codes[i + 1].LoadsField(OverheadField))
                    continue;

                if (IsBeq(codes[i + 2].opcode)
                    && IsLdloc(codes[i + 3].opcode)
                    && codes[i + 4].LoadsField(EyeCoverField)
                    && codes[i + 5].opcode == OpCodes.Ceq
                    && IsBr(codes[i + 6].opcode)
                    && codes[i + 7].opcode == OpCodes.Ldc_I4_1
                    && IsStloc(codes[i + 8].opcode))
                {
                    codes.RemoveRange(i + 1, 7);
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, ManagerPredicate));
                    return true;
                }

                // IL variant B: both field comparisons are explicit ceq instructions.
                if (codes[i + 2].opcode == OpCodes.Ceq
                    && IsBrTrue(codes[i + 3].opcode)
                    && IsLdloc(codes[i + 4].opcode)
                    && codes[i + 5].LoadsField(EyeCoverField)
                    && codes[i + 6].opcode == OpCodes.Ceq
                    && IsBr(codes[i + 7].opcode)
                    && codes[i + 8].opcode == OpCodes.Ldc_I4_1
                    && i + 9 < codes.Count
                    && IsStloc(codes[i + 9].opcode))
                {
                    codes.RemoveRange(i + 1, 8);
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, ManagerPredicate));
                    return true;
                }
            }
            return false;
        }

        private static bool IsLdloc(OpCode op) =>
            op == OpCodes.Ldloc || op == OpCodes.Ldloc_S
            || op == OpCodes.Ldloc_0 || op == OpCodes.Ldloc_1
            || op == OpCodes.Ldloc_2 || op == OpCodes.Ldloc_3;

        private static bool IsStloc(OpCode op) =>
            op == OpCodes.Stloc || op == OpCodes.Stloc_S
            || op == OpCodes.Stloc_0 || op == OpCodes.Stloc_1
            || op == OpCodes.Stloc_2 || op == OpCodes.Stloc_3;

        private static bool IsBeq(OpCode op) => op == OpCodes.Beq || op == OpCodes.Beq_S;
        private static bool IsBr(OpCode op) => op == OpCodes.Br || op == OpCodes.Br_S;
        private static bool IsBrTrue(OpCode op) => op == OpCodes.Brtrue || op == OpCodes.Brtrue_S;
    }
}