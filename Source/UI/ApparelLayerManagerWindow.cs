using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.ApparelLayerManager.Runtime;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.ApparelLayerManager.UI
{
    public sealed class ApparelLayerManagerWindow : Window
    {
        private const string AllModsKey = "__ALL_APPAREL_LAYER_MODS__";
        private const string CoreModKey = "__CORE_APPAREL_LAYER_MOD__";
        private const float ModPaneWidth = 205f;
        private const float LayerPaneWidth = 292f;
        private const float PaneGap = 7f;
        private const float SearchHeight = 24f;
        private const float ModRowHeight = 28f;
        private const float LayerRowHeight = 48f;
        private const float ApparelCellWidth = 98f;
        private const float ApparelCellHeight = 112f;
        private const float ApparelCellGap = 4f;

        private readonly ApparelLayerManagerMod mod;
        private readonly List<ApparelLayerDef> allLayers = new List<ApparelLayerDef>();
        private readonly List<ModLayerGroup> modGroups = new List<ModLayerGroup>();
        private readonly Dictionary<string, List<ThingDef>> apparelByLayer = new Dictionary<string, List<ThingDef>>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> inputBuffers = new Dictionary<string, string>(StringComparer.Ordinal);
        private string selectedModKey = AllModsKey;
        private string selectedLayerDefName;
        private string modSearch = string.Empty;
        private string layerSearch = string.Empty;
        private string apparelSearch = string.Empty;
        private Vector2 modScroll;
        private Vector2 layerScroll;
        private Vector2 apparelScroll;

        private sealed class ModLayerGroup
        {
            public string Key;
            public string Name;
            public readonly List<ApparelLayerDef> Layers = new List<ApparelLayerDef>();
        }

        public ApparelLayerManagerWindow(ApparelLayerManagerMod mod)
        {
            this.mod = mod;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            draggable = false;
            resizeable = false;
            doCloseX = true;
            doCloseButton = false;
            preventCameraMotion = true;
            BuildLayerIndex();
            BuildApparelIndex();
            LoadInputBuffers();
        }

        public override Vector2 InitialSize => new Vector2(
            Mathf.Min(Verse.UI.screenWidth - 24f, 2200f),
            Mathf.Min(Verse.UI.screenHeight - 48f, 1300f));

        protected override float Margin => 0f;

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawMenuSection(inRect);
            Rect content = inRect.ContractedBy(8f);
            const float toolbarHeight = 50f;
            DrawToolbar(new Rect(content.x, content.y, content.width, toolbarHeight));
            float y = content.y + toolbarHeight + 7f;
            float height = content.yMax - y;
            float rightX = content.x + ModPaneWidth + PaneGap + LayerPaneWidth + PaneGap;
            Rect modPane = new Rect(content.x, y, ModPaneWidth, height);
            Rect layerPane = new Rect(modPane.xMax + PaneGap, y, LayerPaneWidth, height);
            Rect apparelPane = new Rect(layerPane.xMax + PaneGap, y, content.xMax - rightX, height);
            DrawModPane(modPane);
            DrawLayerPane(layerPane);
            DrawApparelPane(apparelPane);
        }

        private void DrawToolbar(Rect rect)
        {
            const float buttonHeight = 30f;
            const float gap = 5f;
            const float applyWidth = 118f;
            const float resetWidth = 108f;
            const float discardWidth = 108f;
            float buttonsWidth = applyWidth + resetWidth + discardWidth + gap * 2f;
            Rect titleRect = new Rect(rect.x, rect.y, Mathf.Max(80f, rect.width - buttonsWidth - 10f), buttonHeight);
            Widgets.Label(titleRect, "LillyApparelLayerManager.WindowTitle".Translate());

            float x = rect.xMax - buttonsWidth;
            Rect apply = new Rect(x, rect.y, applyWidth, buttonHeight);
            if (Widgets.ButtonText(apply, "LillyApparelLayerManager.Apply".Translate())) ApplyWorkingValues();
            TooltipHandler.TipRegion(apply, "LillyApparelLayerManager.ApplyTooltip".Translate());

            Rect reset = new Rect(apply.xMax + gap, rect.y, resetWidth, buttonHeight);
            if (Widgets.ButtonText(reset, "LillyApparelLayerManager.ResetAll".Translate()))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "LillyApparelLayerManager.ResetAllConfirmation".Translate(),
                    ResetAllSettings, true, "LillyApparelLayerManager.ResetAll".Translate()));

            Rect discard = new Rect(reset.xMax + gap, rect.y, discardWidth, buttonHeight);
            if (Widgets.ButtonText(discard, "LillyApparelLayerManager.DiscardChanges".Translate()))
                LoadInputBuffers();

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(titleRect.x, rect.y + buttonHeight, titleRect.width, 18f),
                "LillyApparelLayerManager.PendingCount".Translate(CountPendingChanges()));
            Text.Font = GameFont.Small;
        }

        private void DrawModPane(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Rect title = new Rect(inner.x, inner.y, inner.width, 24f);
            Widgets.Label(title, "LillyApparelLayerManager.Mods".Translate());
            Rect search = new Rect(inner.x, title.yMax + 2f, inner.width, SearchHeight);
            string nextSearch = DrawSearchField(search, modSearch);
            if (nextSearch != modSearch) { modSearch = nextSearch; modScroll = Vector2.zero; }

            Rect list = new Rect(inner.x, search.yMax + 4f, inner.width, inner.yMax - search.yMax - 4f);
            List<ModLayerGroup> visible = modGroups.Where(g => Contains(g.Name, modSearch)).ToList();
            float viewWidth = Mathf.Max(1f, list.width - 16f);
            Rect view = new Rect(0f, 0f, viewWidth, Mathf.Max(list.height, (visible.Count + 1) * ModRowHeight));
            Widgets.BeginScrollView(list, ref modScroll, view);
            DrawModRow(new Rect(0f, 0f, viewWidth, ModRowHeight), AllModsKey,
                "LillyApparelLayerManager.AllMods".Translate() + " (" + allLayers.Count + ")");
            for (int i = 0; i < visible.Count; i++)
                DrawModRow(new Rect(0f, (i + 1) * ModRowHeight, viewWidth, ModRowHeight),
                    visible[i].Key, visible[i].Name + " (" + visible[i].Layers.Count + ")");
            Widgets.EndScrollView();
        }

        private void DrawModRow(Rect row, string key, string label)
        {
            if (selectedModKey == key) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            Rect labelRect = row.ContractedBy(5f);
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, label));
            if (Widgets.ButtonInvisible(row))
            {
                selectedModKey = key;
                EnsureSelectedLayer();
                layerScroll = Vector2.zero;
                apparelScroll = Vector2.zero;
            }
            TooltipHandler.TipRegion(row, label);
        }

        private void DrawLayerPane(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Rect title = new Rect(inner.x, inner.y, inner.width, 24f);
            Widgets.Label(title, "LillyApparelLayerManager.Layers".Translate());
            Rect search = new Rect(inner.x, title.yMax + 2f, inner.width, SearchHeight);
            string nextSearch = DrawSearchField(search, layerSearch);
            if (nextSearch != layerSearch) { layerSearch = nextSearch; layerScroll = Vector2.zero; }

            Rect list = new Rect(inner.x, search.yMax + 4f, inner.width, inner.yMax - search.yMax - 4f);
            List<ApparelLayerDef> visible = GetSelectedModLayers()
                .Where(l => Contains(l.LabelCap.ToString(), layerSearch) || Contains(l.defName, layerSearch))
                .ToList();
            float viewWidth = Mathf.Max(1f, list.width - 16f);
            Rect view = new Rect(0f, 0f, viewWidth, Mathf.Max(list.height, visible.Count * LayerRowHeight));
            Widgets.BeginScrollView(list, ref layerScroll, view);

            for (int i = 0; i < visible.Count; i++)
            {
                ApparelLayerDef layer = visible[i];
                Rect row = new Rect(0f, i * LayerRowHeight, viewWidth, LayerRowHeight);
                Rect select = new Rect(row.x, row.y, Mathf.Max(40f, row.width - 84f), row.height);
                if (selectedLayerDefName == layer.defName) Widgets.DrawHighlightSelected(select);
                Widgets.DrawHighlightIfMouseover(select);

                Rect name = new Rect(select.x + 5f, row.y + 3f, select.width - 10f, 20f);
                Widgets.Label(name, Text.ClampTextWithEllipsis(name, layer.LabelCap.ToString()));
                Text.Font = GameFont.Tiny;
                Rect original = new Rect(select.x + 5f, row.y + 24f, select.width - 10f, 17f);
                Widgets.Label(original, "LillyApparelLayerManager.OriginalValue".Translate(
                    ApparelLayerOrderController.GetOriginalDrawOrder(layer)));
                Text.Font = GameFont.Small;

                Rect input = new Rect(row.xMax - 78f, row.y + 8f, 74f, 28f);
                string current = inputBuffers.TryGetValue(layer.defName, out string buffer)
                    ? buffer : layer.drawOrder.ToString(CultureInfo.InvariantCulture);
                string updated = Widgets.TextField(input, current);
                if (updated != current) inputBuffers[layer.defName] = updated;

                if (Widgets.ButtonInvisible(select))
                {
                    selectedLayerDefName = layer.defName;
                    apparelScroll = Vector2.zero;
                }
                TooltipHandler.TipRegion(row,
                    layer.LabelCap + "\nDefName: " + layer.defName);
            }
            if (visible.Count == 0)
                Widgets.Label(new Rect(6f, 6f, viewWidth - 12f, 30f), "LillyApparelLayerManager.NoLayers".Translate());
            Widgets.EndScrollView();
        }

        private void DrawApparelPane(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            ApparelLayerDef selected = GetSelectedLayer();
            string heading = selected == null
                ? "LillyApparelLayerManager.Apparel".Translate()
                : selected.LabelCap + " - " + "LillyApparelLayerManager.Apparel".Translate();
            const float ruleButtonWidth = 154f;
            Rect title = new Rect(inner.x, inner.y, Mathf.Max(80f, inner.width - ruleButtonWidth - 6f), 24f);
            Widgets.Label(title, Text.ClampTextWithEllipsis(title, heading));
            Rect ruleButton = new Rect(title.xMax + 6f, inner.y, ruleButtonWidth, 24f);
            if (selected != null
                && Widgets.ButtonText(ruleButton, "LillyApparelLayerManager.EditLayerRule".Translate()))
            {
                Find.WindowStack.Add(new ApparelLayerRenderRuleWindow(mod, selected));
            }
            Rect search = new Rect(inner.x, title.yMax + 2f, inner.width, SearchHeight);
            string nextSearch = DrawSearchField(search, apparelSearch);
            if (nextSearch != apparelSearch) { apparelSearch = nextSearch; apparelScroll = Vector2.zero; }
            Rect grid = new Rect(inner.x, search.yMax + 4f, inner.width, inner.yMax - search.yMax - 4f);

            if (selected == null)
            {
                Widgets.Label(new Rect(grid.x + 8f, grid.y + 8f, grid.width - 16f, 30f),
                    "LillyApparelLayerManager.NoLayerSelected".Translate());
                return;
            }

            List<ThingDef> source = apparelByLayer.TryGetValue(selected.defName, out List<ThingDef> found)
                ? found : new List<ThingDef>();
            List<ThingDef> visible = source.Where(d =>
                Contains(d.LabelCap.ToString(), apparelSearch)
                || Contains(d.defName, apparelSearch)
                || Contains(ModName(d.modContentPack), apparelSearch)
                || Contains(d.modContentPack == null ? null : d.modContentPack.PackageId, apparelSearch)).ToList();

            float viewWidth = Mathf.Max(1f, grid.width - 16f);
            int columns = Mathf.Max(1, Mathf.FloorToInt((viewWidth + ApparelCellGap) / (ApparelCellWidth + ApparelCellGap)));
            int rows = (visible.Count + columns - 1) / columns;
            Rect view = new Rect(0f, 0f, viewWidth, Mathf.Max(grid.height, rows * ApparelCellHeight));
            Widgets.BeginScrollView(grid, ref apparelScroll, view);

            if (visible.Count == 0)
                Widgets.Label(new Rect(8f, 8f, viewWidth - 16f, 30f), "LillyApparelLayerManager.NoApparel".Translate());
            else
            {
                int first = Mathf.Max(0, Mathf.FloorToInt(apparelScroll.y / ApparelCellHeight) - 1);
                int last = Mathf.Min(rows - 1, Mathf.CeilToInt((apparelScroll.y + grid.height) / ApparelCellHeight) + 1);
                GameFont oldFont = Text.Font;
                TextAnchor oldAnchor = Text.Anchor;
                bool oldWrap = Text.WordWrap;

                for (int r = first; r <= last; r++)
                for (int c = 0; c < columns; c++)
                {
                    int index = r * columns + c;
                    if (index >= visible.Count) break;
                    ThingDef def = visible[index];
                    Rect cell = new Rect(c * (ApparelCellWidth + ApparelCellGap),
                        r * ApparelCellHeight, ApparelCellWidth, ApparelCellHeight - 2f);
                    Widgets.DrawBox(cell, 1);
                    Rect icon = new Rect(cell.x + 14f, cell.y + 4f, 70f, 70f);
                    Widgets.DefIcon(icon, def, drawPlaceholder: true);
                    Rect label = new Rect(cell.x + 3f, icon.yMax + 2f, cell.width - 6f, 30f);
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Text.WordWrap = false;
                    Widgets.Label(label, Text.ClampTextWithEllipsis(label, def.LabelCap.ToString()));
                    TooltipHandler.TipRegion(cell, def.LabelCap + "\nDefName: " + def.defName
                        + "\nMod: " + ModName(def.modContentPack));
                }
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                Text.WordWrap = oldWrap;
            }
            Widgets.EndScrollView();
        }

        private string DrawSearchField(Rect rect, string value)
        {
            const float labelWidth = 48f;
            Rect label = new Rect(rect.x, rect.y, labelWidth, rect.height);
            Widgets.Label(label, "LillyApparelLayerManager.Search".Translate());
            Rect field = new Rect(label.xMax, rect.y, Mathf.Max(1f, rect.width - labelWidth), rect.height);
            return Widgets.TextField(field, value ?? string.Empty);
        }

        private List<ApparelLayerDef> GetSelectedModLayers()
        {
            if (selectedModKey == AllModsKey) return allLayers;
            ModLayerGroup group = modGroups.FirstOrDefault(g => g.Key == selectedModKey);
            return group == null ? new List<ApparelLayerDef>() : group.Layers;
        }

        private ApparelLayerDef GetSelectedLayer()
        {
            return string.IsNullOrWhiteSpace(selectedLayerDefName)
                ? null : allLayers.FirstOrDefault(l => l.defName == selectedLayerDefName);
        }

        private void EnsureSelectedLayer()
        {
            List<ApparelLayerDef> scope = GetSelectedModLayers();
            if (scope.Count == 0) { selectedLayerDefName = null; return; }
            if (!scope.Any(l => l.defName == selectedLayerDefName))
            {
                selectedLayerDefName = scope[0].defName;
                apparelScroll = Vector2.zero;
            }
        }

        private void BuildLayerIndex()
        {
            allLayers.AddRange(DefDatabase<ApparelLayerDef>.AllDefsListForReading
                .Where(l => l != null)
                .OrderBy(l => l.drawOrder)
                .ThenBy(l => l.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(l => l.defName, StringComparer.Ordinal));

            Dictionary<string, ModLayerGroup> groups = new Dictionary<string, ModLayerGroup>(StringComparer.Ordinal);
            foreach (ApparelLayerDef layer in allLayers)
            {
                string key = ModKey(layer.modContentPack);
                if (!groups.TryGetValue(key, out ModLayerGroup group))
                {
                    group = new ModLayerGroup { Key = key, Name = ModName(layer.modContentPack) };
                    groups.Add(key, group);
                }
                group.Layers.Add(layer);
            }
            modGroups.AddRange(groups.Values);
            modGroups.Sort((a, b) =>
            {
                if (a.Key == CoreModKey && b.Key != CoreModKey) return -1;
                if (b.Key == CoreModKey && a.Key != CoreModKey) return 1;
                return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
            });
            EnsureSelectedLayer();
        }

        private void BuildApparelIndex()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def == null || !def.IsApparel || def.apparel == null || def.apparel.layers == null) continue;
                foreach (ApparelLayerDef layer in def.apparel.layers)
                {
                    if (layer == null) continue;
                    if (!apparelByLayer.TryGetValue(layer.defName, out List<ThingDef> list))
                    {
                        list = new List<ThingDef>();
                        apparelByLayer.Add(layer.defName, list);
                    }
                    list.Add(def);
                }
            }
            foreach (List<ThingDef> list in apparelByLayer.Values)
                list.Sort((a, b) =>
                {
                    int mod = StringComparer.OrdinalIgnoreCase.Compare(ModName(a.modContentPack), ModName(b.modContentPack));
                    if (mod != 0) return mod;
                    int label = StringComparer.OrdinalIgnoreCase.Compare(a.LabelCap.ToString(), b.LabelCap.ToString());
                    return label != 0 ? label : StringComparer.Ordinal.Compare(a.defName, b.defName);
                });
        }

        private void LoadInputBuffers()
        {
            inputBuffers.Clear();
            foreach (ApparelLayerDef layer in allLayers)
                inputBuffers[layer.defName] = layer.drawOrder.ToString(CultureInfo.InvariantCulture);
        }

        private int CountPendingChanges()
        {
            int count = 0;
            foreach (ApparelLayerDef layer in allLayers)
                if (!inputBuffers.TryGetValue(layer.defName, out string text)
                    || !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    || value != layer.drawOrder) count++;
            return count;
        }

        private void ApplyWorkingValues()
        {
            Dictionary<string, int> values = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (ApparelLayerDef layer in allLayers)
            {
                if (!inputBuffers.TryGetValue(layer.defName, out string text)
                    || !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                {
                    Messages.Message("LillyApparelLayerManager.InvalidDrawOrder".Translate(),
                        MessageTypeDefOf.RejectInput, false);
                    return;
                }
                values[layer.defName] = value;
            }
            int changed = ApparelLayerOrderController.SaveAndApply(mod.Settings, values);
            mod.WriteSettings();
            LoadInputBuffers();
            Messages.Message("LillyApparelLayerManager.AppliedCount".Translate(changed),
                MessageTypeDefOf.PositiveEvent, false);
        }

        private void ResetAllSettings()
        {
            int changed = ApparelLayerOrderController.ResetAll(mod.Settings);
            mod.WriteSettings();
            LoadInputBuffers();
            Messages.Message("LillyApparelLayerManager.ResetDone".Translate(changed),
                MessageTypeDefOf.PositiveEvent, false);
        }

        private static bool Contains(string value, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            return !string.IsNullOrEmpty(value) && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ModKey(ModContentPack pack)
        {
            if (pack == null) return CoreModKey;
            return string.IsNullOrWhiteSpace(pack.PackageId) ? pack.Name : pack.PackageId;
        }

        private static string ModName(ModContentPack pack)
        {
            return pack == null ? "Core" : pack.Name;
        }
    }
}