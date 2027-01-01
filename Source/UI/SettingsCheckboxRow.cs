using UnityEngine;
using Verse;

namespace Lilly.ApparelLayerManager.UI
{
    /// <summary>
    /// Draws a compact checkbox with the box on the left and its label on the right.
    /// </summary>
    internal static class SettingsCheckboxRow
    {
        public static bool Draw(Rect rect, string label, bool currentValue, string tooltip = null)
        {
            Widgets.DrawHighlightIfMouseover(rect);

            const float checkboxSize = 24f;
            Rect checkboxRect = new Rect(
                rect.x + 2f,
                rect.y + (rect.height - checkboxSize) * 0.5f,
                checkboxSize,
                checkboxSize);
            Rect labelRect = new Rect(
                checkboxRect.xMax + 8f,
                rect.y,
                Mathf.Max(1f, rect.xMax - checkboxRect.xMax - 8f),
                rect.height);

            Widgets.CheckboxDraw(
                checkboxRect.x,
                checkboxRect.y,
                currentValue,
                false,
                checkboxSize);
            Widgets.Label(labelRect, label);

            if (!string.IsNullOrEmpty(tooltip))
                TooltipHandler.TipRegion(rect, tooltip);

            return Widgets.ButtonInvisible(rect, false)
                ? !currentValue
                : currentValue;
        }
    }
}
