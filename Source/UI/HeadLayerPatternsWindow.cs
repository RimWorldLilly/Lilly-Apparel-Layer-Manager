using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager.Runtime;
using UnityEngine;
using Verse;

namespace Lilly.ApparelLayerManager.UI
{
    public sealed class HeadLayerPatternsWindow : Window
    {
        private readonly ApparelLayerManagerMod mod;
        private readonly List<string> patterns;
        private string newPattern = string.Empty;
        private Vector2 scroll;

        public HeadLayerPatternsWindow(ApparelLayerManagerMod mod)
        {
            this.mod = mod;
            mod.Settings.EnsureDefaults();
            patterns = new List<string>(mod.Settings.HeadLayerPatterns);

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            draggable = false;
            resizeable = false;
            doCloseX = true;
            doCloseButton = false;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize => new Vector2(650f, 500f);

        protected override float Margin => 10f;

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 28f),
                "LillyApparelLayerManager.HeadPatternsTitle".Translate());
            Widgets.Label(new Rect(inRect.x, inRect.y + 30f, inRect.width, 36f),
                "LillyApparelLayerManager.HeadPatternsDescription".Translate());

            float rowHeight = 32f;
            float listY = inRect.y + 72f;
            Rect listRect = new Rect(inRect.x, listY, inRect.width, Mathf.Max(80f, inRect.height - 142f));
            float contentHeight = Mathf.Max(listRect.height, patterns.Count * rowHeight);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, contentHeight);
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);

            int removeIndex = -1;
            for (int i = 0; i < patterns.Count; i++)
            {
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight - 2f);
                Rect field = new Rect(row.x, row.y, row.width - 78f, row.height);
                string updated = Widgets.TextField(field, patterns[i] ?? string.Empty);
                if (updated != patterns[i])
                    patterns[i] = updated;

                Rect remove = new Rect(field.xMax + 6f, row.y, 70f, row.height);
                if (Widgets.ButtonText(remove, "LillyApparelLayerManager.Remove".Translate()))
                {
                    removeIndex = i;
                    break;
                }
            }
            Widgets.EndScrollView();

            if (removeIndex >= 0)
                patterns.RemoveAt(removeIndex);

            float addY = listRect.yMax + 7f;
            Rect addField = new Rect(inRect.x, addY, inRect.width - 94f, 28f);
            newPattern = Widgets.TextField(addField, newPattern);
            Rect addButton = new Rect(addField.xMax + 6f, addY, 88f, 28f);
            if (Widgets.ButtonText(addButton, "LillyApparelLayerManager.Add".Translate()))
            {
                string value = (newPattern ?? string.Empty).Trim();
                if (value.Length > 0 && !patterns.Contains(value, StringComparer.OrdinalIgnoreCase))
                {
                    patterns.Add(value);
                    newPattern = string.Empty;
                }
            }

            float buttonY = inRect.yMax - 32f;
            Rect defaults = new Rect(inRect.x, buttonY, 154f, 28f);
            if (Widgets.ButtonText(defaults, "LillyApparelLayerManager.RestoreHeadPatterns".Translate()))
            {
                patterns.Clear();
                patterns.Add("*_Overhead");
                patterns.Add("*_EyeCover");
            }

            Rect save = new Rect(inRect.xMax - 102f, buttonY, 102f, 28f);
            if (Widgets.ButtonText(save, "LillyApparelLayerManager.Save".Translate()))
                Save();
        }

        private void Save()
        {
            if (mod?.Settings == null)
                return;

            mod.Settings.HeadLayerPatterns = patterns
                .Where(pattern => !string.IsNullOrWhiteSpace(pattern))
                .Select(pattern => pattern.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            mod.Settings.EnsureDefaults();
            mod.WriteSettings();
            ApparelLayerRenderUtility.InvalidateCache();
            ApparelLayerOrderController.RefreshPawnRenderCaches();
            Messages.Message(
                "LillyApparelLayerManager.HeadPatternsSaved".Translate(mod.Settings.HeadLayerPatterns.Count),
                MessageTypeDefOf.PositiveEvent,
                false);
            Close();
        }
    }
}
