using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager.Defs;
using Lilly.ApparelLayerManager.Settings;
using Lilly.ApparelLayerManager.Runtime;
using UnityEngine;
using Verse;

namespace Lilly.ApparelLayerManager.UI
{
    public sealed class ApparelLayerRenderRuleWindow : Window
    {
        private readonly ApparelLayerManagerMod mod;
        private readonly ApparelLayerDef layer;
        private readonly HashSet<ApparelRenderCoverageArea> areas;
        private bool behind;

        public ApparelLayerRenderRuleWindow(ApparelLayerManagerMod mod, ApparelLayerDef layer)
        {
            this.mod = mod;
            this.layer = layer;
            ApparelLayerRenderDefault saved = mod.Settings.GetLayerRenderDefault(layer?.defName);
            areas = new HashSet<ApparelRenderCoverageArea>(
                saved?.Areas ?? new List<ApparelRenderCoverageArea>());
            behind = saved?.Behind == true;

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            draggable = false;
            resizeable = false;
            doCloseX = true;
            doCloseButton = false;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize => new Vector2(570f, 500f);

        protected override float Margin => 10f;

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f),
                "LillyApparelLayerManager.LayerRuleTitle".Translate(layer?.LabelCap ?? "Unknown"));
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inRect.x, inRect.y + 30f, inRect.width, 28f),
                "LillyApparelLayerManager.LayerRuleDescription".Translate(layer?.defName ?? string.Empty));
            Text.Font = GameFont.Small;

            float y = inRect.y + 65f;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f),
                "LillyApparelLayerManager.CoverageAreas".Translate());
            y += 28f;

            float rowHeight = 27f;
            Rect listRect = new Rect(inRect.x, y, inRect.width, 8f * rowHeight + 8f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, listRect.height);
            Vector2 scroll = Vector2.zero;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            ApparelRenderCoverageArea[] values =
                (ApparelRenderCoverageArea[])Enum.GetValues(typeof(ApparelRenderCoverageArea));
            for (int i = 0; i < values.Length; i++)
            {
                ApparelRenderCoverageArea area = values[i];
                bool selected = areas.Contains(area);
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight);
                Widgets.CheckboxLabeled(
                    row,
                    ("LillyApparelLayerManager.Area_" + area).Translate(),
                    ref selected);
                if (selected) areas.Add(area);
                else areas.Remove(area);
            }
            Widgets.EndScrollView();

            y = listRect.yMax + 10f;
            Widgets.CheckboxLabeled(
                new Rect(inRect.x, y, inRect.width, 28f),
                "LillyApparelLayerManager.Behind".Translate(),
                ref behind);
            TooltipHandler.TipRegion(
                new Rect(inRect.x, y, inRect.width, 28f),
                "LillyApparelLayerManager.BehindTooltip".Translate());

            float buttonY = inRect.yMax - 36f;
            Rect saveRect = new Rect(inRect.xMax - 214f, buttonY, 102f, 30f);
            Rect cancelRect = new Rect(saveRect.xMax + 8f, buttonY, 102f, 30f);
            if (Widgets.ButtonText(saveRect, "LillyApparelLayerManager.Save".Translate()))
                Save();
            if (Widgets.ButtonText(cancelRect, "LillyApparelLayerManager.Cancel".Translate()))
                Close();
        }

        private void Save()
        {
            if (layer == null || mod?.Settings == null)
                return;

            mod.Settings.SetLayerRenderDefault(layer.defName, areas, behind);
            mod.WriteSettings();
            ApparelLayerRenderUtility.InvalidateCache();
            ApparelLayerOrderController.RefreshPawnRenderCaches();
            Messages.Message(
                "LillyApparelLayerManager.LayerRuleSaved".Translate(layer.LabelCap),
                MessageTypeDefOf.PositiveEvent,
                false);
            Close();
        }
    }
}
