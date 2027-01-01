using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager.Settings;
using UnityEngine;
using Verse;

namespace Lilly.ApparelLayerManager.UI
{
    public sealed class HeadAttachedLayerPatternsWindow : Window
    {
        private const float RowHeight = 36f;
        private const float RemoveButtonWidth = 90f;

        private readonly ApparelLayerManagerMod mod;
        private readonly List<string> patterns;
        private string newPattern = string.Empty;
        private Vector2 scrollPosition;

        public HeadAttachedLayerPatternsWindow(ApparelLayerManagerMod mod)
        {
            this.mod = mod;
            patterns = new List<string>(mod.Settings.HeadAttachedLayerPatterns ?? new List<string>());
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            draggable = false;
            resizeable = false;
            doCloseX = true;
            doCloseButton = false;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize => new Vector2(
            Mathf.Min(Verse.UI.screenWidth - 24f, 820f),
            Mathf.Min(Verse.UI.screenHeight - 48f, 650f));

        protected override float Margin => 0f;

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawMenuSection(inRect);
            Rect content = inRect.ContractedBy(8f);

            Widgets.Label(
                new Rect(content.x, content.y, content.width, 26f),
                "LillyApparelLayerManager.HeadPatternsWindowTitle".Translate());
            Widgets.Label(
                new Rect(content.x, content.y + 28f, content.width, 42f),
                "LillyApparelLayerManager.HeadPatternsExplanation".Translate());

            float addY = content.y + 75f;
            const float addButtonWidth = 100f;
            Rect addField = new Rect(content.x, addY, content.width - addButtonWidth - 8f, 30f);
            newPattern = Widgets.TextField(addField, newPattern);
            if (Widgets.ButtonText(
                new Rect(addField.xMax + 8f, addY, addButtonWidth, 30f),
                "LillyApparelLayerManager.AddPattern".Translate()))
                AddPattern();

            float footerHeight = 38f;
            Rect listRect = new Rect(
                content.x,
                addY + 38f,
                content.width,
                content.yMax - addY - 38f - footerHeight - 8f);
            DrawPatternList(listRect);

            DrawFooter(new Rect(content.x, content.yMax - footerHeight, content.width, footerHeight));
        }

        private void DrawPatternList(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(5f);
            float viewWidth = Mathf.Max(1f, inner.width - 18f);
            Rect viewRect = new Rect(0f, 0f, viewWidth,
                Mathf.Max(inner.height, patterns.Count * RowHeight));
            Widgets.BeginScrollView(inner, ref scrollPosition, viewRect);

            if (patterns.Count == 0)
            {
                Widgets.Label(new Rect(8f, 8f, viewWidth - 16f, 28f),
                    "LillyApparelLayerManager.NoHeadPatterns".Translate());
            }

            for (int i = 0; i < patterns.Count; i++)
            {
                float y = i * RowHeight;
                Rect row = new Rect(0f, y, viewWidth, RowHeight - 3f);
                Rect field = new Rect(row.x + 4f, row.y + 2f,
                    row.width - RemoveButtonWidth - 14f, 28f);
                string updated = Widgets.TextField(field, patterns[i] ?? string.Empty);
                if (updated != patterns[i])
                    patterns[i] = updated;

                Rect remove = new Rect(field.xMax + 6f, row.y + 2f, RemoveButtonWidth, 28f);
                if (Widgets.ButtonText(remove, "LillyApparelLayerManager.RemovePattern".Translate()))
                {
                    patterns.RemoveAt(i);
                    i--;
                }
            }

            Widgets.EndScrollView();
        }

        private void DrawFooter(Rect rect)
        {
            const float buttonWidth = 150f;
            const float gap = 8f;
            float total = buttonWidth * 3f + gap * 2f;
            float x = rect.xMax - total;

            if (Widgets.ButtonText(
                new Rect(x, rect.y + 2f, buttonWidth, 32f),
                "LillyApparelLayerManager.RestoreDefaultPatterns".Translate()))
                RestoreDefaults();
            x += buttonWidth + gap;

            if (Widgets.ButtonText(
                new Rect(x, rect.y + 2f, buttonWidth, 32f),
                "LillyApparelLayerManager.SavePatterns".Translate()))
                SavePatterns();
            x += buttonWidth + gap;

            if (Widgets.ButtonText(
                new Rect(x, rect.y + 2f, buttonWidth, 32f),
                "LillyApparelLayerManager.Close".Translate()))
                Find.WindowStack.TryRemove(this, true);
        }

        private void AddPattern()
        {
            string candidate = (newPattern ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                Messages.Message(
                    "LillyApparelLayerManager.EmptyPatternRejected".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            if (patterns.Any(pattern => string.Equals(
                (pattern ?? string.Empty).Trim(), candidate, StringComparison.OrdinalIgnoreCase)))
            {
                Messages.Message(
                    "LillyApparelLayerManager.DuplicatePatternRejected".Translate(candidate),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            patterns.Add(candidate);
            newPattern = string.Empty;
            scrollPosition.y = Mathf.Max(0f, patterns.Count * RowHeight - 120f);
        }

        private void RestoreDefaults()
        {
            patterns.Clear();
            patterns.Add("*_Overhead");
            patterns.Add("*_EyeCover");
            scrollPosition = Vector2.zero;
        }

        private void SavePatterns()
        {
            List<string> normalized = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string raw in patterns)
            {
                string pattern = (raw ?? string.Empty).Trim();
                if (pattern.Length == 0)
                {
                    Messages.Message(
                        "LillyApparelLayerManager.EmptyPatternRejected".Translate(),
                        MessageTypeDefOf.RejectInput,
                        false);
                    return;
                }

                if (!seen.Add(pattern))
                {
                    Messages.Message(
                        "LillyApparelLayerManager.DuplicatePatternRejected".Translate(pattern),
                        MessageTypeDefOf.RejectInput,
                        false);
                    return;
                }
                normalized.Add(pattern);
            }

            mod.Settings.HeadAttachedLayerPatterns = normalized;
            mod.Settings.EnsureDefaults();
            mod.WriteSettings();
            ApparelRenderCoverageUtility.NotifyRenderingRulesChanged();

            Messages.Message(
                "LillyApparelLayerManager.PatternsSaved".Translate(normalized.Count),
                MessageTypeDefOf.PositiveEvent,
                false);
        }
    }
}
