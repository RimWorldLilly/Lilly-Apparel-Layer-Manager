using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Lilly.ApparelLayerManager.Runtime;
using RimWorld;
using Verse;

namespace Lilly.ApparelLayerManager.Patches
{
    /// <summary>
    /// Replaces RimWorld 1.7's hard-coded Overhead/EyeCover comparison with the
    /// manager's configurable wildcard-based ApparelLayerDef classifier.
    /// </summary>
    [HarmonyPatch]
    internal static class DynamicPawnRenderNodeSetupApparelLayerPatch
    {
        private static readonly FieldInfo OverheadField =
            AccessTools.Field(typeof(ApparelLayerDefOf), nameof(ApparelLayerDefOf.Overhead));

        private static readonly FieldInfo EyeCoverField =
            AccessTools.Field(typeof(ApparelLayerDefOf), nameof(ApparelLayerDefOf.EyeCover));

        private static readonly MethodInfo IsHeadLayerMethod =
            AccessTools.Method(typeof(ApparelLayerRenderUtility),
                nameof(ApparelLayerRenderUtility.IsHeadAttachedLayerForRendering));

        private static MethodBase TargetMethod()
        {
            MethodInfo processApparel = AccessTools.Method(
                typeof(DynamicPawnRenderNodeSetup_Apparel), "ProcessApparel");
            return processApparel != null
                ? AccessTools.EnumeratorMoveNext(processApparel)
                : null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            bool patched = false;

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
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, IsHeadLayerMethod));
                    patched = true;
                    break;
                }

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
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, IsHeadLayerMethod));
                    patched = true;
                    break;
                }
            }

            if (!patched)
            {
                Log.Warning("[Lilly Apparel Layer Manager] DynamicPawnRenderNodeSetup_Apparel.ProcessApparel "
                    + "IL did not match the expected RimWorld 1.7 Overhead/EyeCover comparison. "
                    + "Custom head-layer patterns may not be redirected to the head render node.");
            }

            return codes;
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
