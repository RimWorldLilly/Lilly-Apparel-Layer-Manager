using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.ApparelLayerManager.Runtime;
using Lilly.ApparelLayerManager.Settings;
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
        private const float RenderPaneWidth = 430f;
        private const float AreaRowHeight = 31f;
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
        private Vector2 renderDefaultsScroll;
        private readonly Dictionary<string, RuleDraft> renderRuleDrafts =
            new Dictionary<string, RuleDraft>(StringComparer.Ordinal);
        private readonly HashSet<string> dirtyRenderRuleDefNames =
            new HashSet<string>(StringComparer.Ordinal);

        private static readonly ApparelRenderArea[] BodyAreas =
        {
            ApparelRenderArea.TorsoUpper,
            ApparelRenderArea.TorsoLower,
            ApparelRenderArea.ChestAccessory,
            ApparelRenderArea.WaistAccessory,
            ApparelRenderArea.BackAccessory
        };

        private static readonly ApparelRenderArea[] HeadAreas =
        {
            ApparelRenderArea.Eyes,
            ApparelRenderArea.Ears,
            ApparelRenderArea.HeadTop
        };

        private sealed class ModLayerGroup
        {
            public string Key;
            public string Name;
            public readonly List<ApparelLayerDef> Layers = new List<ApparelLayerDef>();
        }

        private sealed class RuleDraft
        {
            public bool Configured;
            public bool HasUserOverride;
            public bool RemoveUserOverride;
            public bool Behind;
            public readonly bool?[] DirectionalBehind = new bool?[4];
            public string SourceKey = "LillyApparelLayerManager.RuleSourceUnconfigured";
            public readonly HashSet<ApparelRenderArea> Areas =
                new HashSet<ApparelRenderArea>();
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
            LoadRenderDrafts();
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
            float modWidth = Mathf.Min(ModPaneWidth, content.width * 0.18f);
            float layerWidth = Mathf.Min(LayerPaneWidth, content.width * 0.25f);
            float renderWidth = Mathf.Min(RenderPaneWidth, content.width * 0.31f);
            Rect modPane = new Rect(content.x, y, modWidth, height);
            Rect layerPane = new Rect(modPane.xMax + PaneGap, y, layerWidth, height);
            Rect renderPane = new Rect(layerPane.xMax + PaneGap, y, renderWidth, height);
            Rect apparelPane = new Rect(renderPane.xMax + PaneGap, y,
                content.xMax - renderPane.xMax - PaneGap, height);
            DrawModPane(modPane);
            DrawLayerPane(layerPane);
            DrawRenderDefaultsPane(renderPane);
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
                DiscardPendingChanges();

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
                    renderDefaultsScroll = Vector2.zero;
                }
                TooltipHandler.TipRegion(row,
                    layer.LabelCap + "\nDefName: " + layer.defName);
            }
            if (visible.Count == 0)
                Widgets.Label(new Rect(6f, 6f, viewWidth - 12f, 30f), "LillyApparelLayerManager.NoLayers".Translate());
            Widgets.EndScrollView();
        }


        private void DrawRenderDefaultsPane(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            const float headerHeight = 44f;
            const float removeWidth = 108f;

            Rect title = new Rect(inner.x, inner.y, inner.width - removeWidth - 6f, 24f);
            Widgets.Label(title, "LillyApparelLayerManager.RenderingDefaultsPaneTitle".Translate());
            ApparelLayerDef layer = GetSelectedLayer();
            RuleDraft draft = layer == null ? null : GetRenderDraft(layer.defName);

            Rect remove = new Rect(inner.xMax - removeWidth, inner.y, removeWidth, 26f);
            bool canRemove = draft != null && draft.HasUserOverride && !draft.RemoveUserOverride;
            if (Widgets.ButtonText(remove,
                "LillyApparelLayerManager.RemoveRule".Translate(), true, true, canRemove))
                RemoveSelectedRenderRule();
            TooltipHandler.TipRegion(remove,
                "LillyApparelLayerManager.RemoveRuleTooltip".Translate());

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, inner.y + 25f, inner.width, 18f),
                "LillyApparelLayerManager.RenderDefaultsApplyHint".Translate());
            Text.Font = GameFont.Small;

            Rect editor = new Rect(inner.x, inner.y + headerHeight,
                inner.width, Mathf.Max(1f, inner.height - headerHeight));
            if (layer == null)
            {
                Widgets.Label(new Rect(editor.x + 6f, editor.y + 6f, editor.width - 12f, 42f),
                    "LillyApparelLayerManager.SelectLayerForDefaults".Translate());
                return;
            }

            const float editorContentHeight = 700f;
            float viewWidth = Mathf.Max(1f, editor.width - 18f);
            Rect viewRect = new Rect(0f, 0f, viewWidth, Mathf.Max(editor.height, editorContentHeight));
            Widgets.BeginScrollView(editor, ref renderDefaultsScroll, viewRect);
            DrawRenderRuleEditorContent(
                new Rect(0f, 0f, viewRect.width, editorContentHeight), layer, draft);
            Widgets.EndScrollView();
        }

        private void DrawRenderRuleEditorContent(Rect rect, ApparelLayerDef layer, RuleDraft draft)
        {
            Rect inner = rect.ContractedBy(8f);
            float y = inner.y;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, y, inner.width, 28f), layer.LabelCap.ToString());
            Text.Font = GameFont.Small;
            y += 28f;

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, y, inner.width, 20f),
                "LillyApparelLayerManager.LayerIdentity".Translate(layer.defName, ModName(layer.modContentPack)));
            Text.Font = GameFont.Small;
            y += 24f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 22f), draft.SourceKey.Translate());
            y += 26f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyApparelLayerManager.CoverageAreasIntro".Translate());
            y += 24f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyApparelLayerManager.BodyCoverageGroup".Translate());
            y += 24f;
            foreach (ApparelRenderArea area in BodyAreas)
                DrawRenderAreaCheckbox(inner, ref y, layer.defName, draft, area);

            y += 4f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyApparelLayerManager.HeadCoverageGroup".Translate());
            y += 24f;
            foreach (ApparelRenderArea area in HeadAreas)
                DrawRenderAreaCheckbox(inner, ref y, layer.defName, draft, area);

            y += 4f;
            bool nextBehind = SettingsCheckboxRow.Draw(
                new Rect(inner.x, y, inner.width, AreaRowHeight),
                "LillyApparelLayerManager.BehindDefault".Translate(),
                draft.Behind,
                "LillyApparelLayerManager.BehindDefaultTooltip".Translate());
            if (nextBehind != draft.Behind)
            {
                draft.Behind = nextBehind;
                MarkRenderRuleDirty(layer.defName, draft);
            }

            y += AreaRowHeight + 4f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 22f),
                "LillyApparelLayerManager.DirectionBehindGroup".Translate());
            y += 24f;
            for (int i = 0; i < 4; i++)
                DrawDirectionalBehindRow(inner, ref y, layer.defName, draft, i);

            Widgets.Label(new Rect(inner.x, y + 4f, inner.width, 42f),
                "LillyApparelLayerManager.LayerRuleScopeNote".Translate());
        }

        private void DrawDirectionalBehindRow(Rect inner, ref float y,
            string defName, RuleDraft draft, int rotationIndex)
        {
            string[] rotationKeys = { "RotationNorth", "RotationEast", "RotationSouth", "RotationWest" };
            bool? current = draft.DirectionalBehind[rotationIndex];
            string valueKey = !current.HasValue ? "DirectionalBehindInherit"
                : current.Value ? "DirectionalBehindEnabled" : "DirectionalBehindDisabled";
            Rect row = new Rect(inner.x, y, inner.width, AreaRowHeight);
            float labelWidth = inner.width * 0.52f;
            Widgets.Label(new Rect(row.x, row.y + 3f, labelWidth - 6f, row.height - 6f),
                ("LillyApparelLayerManager." + rotationKeys[rotationIndex]).Translate());
            string buttonText = ("LillyApparelLayerManager." + valueKey).Translate();
            TooltipHandler.TipRegion(new Rect(inner.x, y, inner.width, AreaRowHeight),
                "LillyApparelLayerManager.DirectionalBehindTooltip".Translate());
            if (Widgets.ButtonText(new Rect(row.x + labelWidth, row.y + 1f,
                inner.width - labelWidth, row.height - 2f), buttonText))
            {
                draft.DirectionalBehind[rotationIndex] =
                    !current.HasValue ? (bool?)true : current.Value ? (bool?)false : null;
                MarkRenderRuleDirty(defName, draft);
            }
            y += AreaRowHeight;
        }

        private void DrawRenderAreaCheckbox(Rect inner, ref float y,
            string defName, RuleDraft draft, ApparelRenderArea area)
        {
            bool current = draft.Areas.Contains(area);
            bool next = SettingsCheckboxRow.Draw(
                new Rect(inner.x, y, inner.width, AreaRowHeight),
                ("LillyApparelLayerManager.Area." + area).Translate(),
                current,
                ("LillyApparelLayerManager.AreaTooltip." + area).Translate());
            if (next != current)
            {
                if (next) draft.Areas.Add(area);
                else draft.Areas.Remove(area);
                MarkRenderRuleDirty(defName, draft);
            }
            y += AreaRowHeight;
        }

        private void MarkRenderRuleDirty(string defName, RuleDraft draft)
        {
            draft.Configured = true;
            draft.HasUserOverride = true;
            draft.RemoveUserOverride = false;
            draft.SourceKey = "LillyApparelLayerManager.RuleSourceUserOverride";
            dirtyRenderRuleDefNames.Add(defName);
        }

        private void RemoveSelectedRenderRule()
        {
            if (string.IsNullOrEmpty(selectedLayerDefName))
                return;
            RuleDraft current = GetRenderDraft(selectedLayerDefName);
            if (!current.HasUserOverride || current.RemoveUserOverride)
                return;
            RuleDraft defaults = CreateRenderDraft(selectedLayerDefName, true);
            defaults.RemoveUserOverride = true;
            renderRuleDrafts[selectedLayerDefName] = defaults;
            dirtyRenderRuleDefNames.Add(selectedLayerDefName);
        }

        private int SaveRenderRules()
        {
            if (dirtyRenderRuleDefNames.Count == 0)
                return 0;
            int count = dirtyRenderRuleDefNames.Count;
            mod.Settings.LayerRenderDefaults ??= new List<ApparelLayerRenderDefault>();
            foreach (string defName in dirtyRenderRuleDefNames)
            {
                RuleDraft draft = GetRenderDraft(defName);
                int index = mod.Settings.LayerRenderDefaults.FindIndex(entry =>
                    entry != null && string.Equals(entry.DefName, defName, StringComparison.Ordinal));
                if (draft.RemoveUserOverride)
                {
                    if (index >= 0 && mod.Settings.LayerRenderDefaults[index].IsUserOverride)
                        mod.Settings.LayerRenderDefaults.RemoveAt(index);
                    continue;
                }
                if (!draft.Configured || !draft.HasUserOverride)
                    continue;
                List<ApparelRenderArea> areas = draft.Areas.OrderBy(area => (int)area).ToList();
                if (index >= 0)
                {
                    ApparelLayerRenderDefault existing = mod.Settings.LayerRenderDefaults[index];
                    existing.Areas = areas;
                    existing.Behind = draft.Behind;
                    existing.BehindByRotation = BuildDirectionalBehindEntries(draft);
                    existing.IsUserOverride = true;
                }
                else
                {
                    mod.Settings.LayerRenderDefaults.Add(
                        new ApparelLayerRenderDefault(defName, draft.Behind, areas.ToArray())
                        {
                            BehindByRotation = BuildDirectionalBehindEntries(draft)
                        });
                }
            }
            return count;
        }

        private void LoadRenderDrafts()
        {
            renderRuleDrafts.Clear();
            dirtyRenderRuleDefNames.Clear();
            foreach (ApparelLayerDef layer in allLayers)
                renderRuleDrafts[layer.defName] = CreateRenderDraft(layer.defName);
        }

        private RuleDraft GetRenderDraft(string defName)
        {
            if (!renderRuleDrafts.TryGetValue(defName, out RuleDraft draft))
            {
                draft = CreateRenderDraft(defName);
                renderRuleDrafts[defName] = draft;
            }
            return draft;
        }

        private RuleDraft CreateRenderDraft(string defName, bool ignoreUserOverride = false)
        {
            ApparelLayerRenderDefault saved = mod.Settings.LayerRenderDefaults.FirstOrDefault(entry =>
                entry != null && string.Equals(entry.DefName, defName, StringComparison.Ordinal));
            ApparelLayerDef layer = allLayers.FirstOrDefault(entry =>
                string.Equals(entry.defName, defName, StringComparison.Ordinal));
            RuleDraft draft = new RuleDraft();

            if (!ignoreUserOverride && saved != null && saved.IsUserOverride)
            {
                draft.Configured = true;
                draft.HasUserOverride = true;
                draft.Behind = saved.Behind;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceUserOverride";
                AddDraftAreas(draft, saved.Areas);
                AddDraftBehind(draft, saved.BehindByRotation);
                return draft;
            }

            ApparelLayerRenderDefaultsExtension modDefaults =
                layer != null ? layer.GetModExtension<ApparelLayerRenderDefaultsExtension>() : null;
            if (modDefaults != null)
            {
                draft.Configured = true;
                draft.Behind = modDefaults.Behind;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceModDefault";
                AddDraftAreas(draft, modDefaults.areas);
                AddDraftBehind(draft, modDefaults.behindByRotation);
                return draft;
            }

            if (saved != null && !saved.IsUserOverride)
            {
                draft.Configured = true;
                draft.Behind = saved.Behind;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceBuiltInDefault";
                AddDraftAreas(draft, saved.Areas);
                AddDraftBehind(draft, saved.BehindByRotation);
                return draft;
            }

            if (TryGetBuiltInRenderDefault(defName, out bool builtInBehind,
                out ApparelRenderArea[] builtInAreas))
            {
                draft.Configured = true;
                draft.Behind = builtInBehind;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceBuiltInDefault";
                AddDraftAreas(draft, builtInAreas);
            }
            return draft;
        }

        private static void AddDraftBehind(
            RuleDraft draft, IEnumerable<ApparelRenderBehindByRotation> entries)
        {
            if (entries == null) return;
            foreach (ApparelRenderBehindByRotation entry in entries)
            {
                if (entry == null) continue;
                int index = ApparelRenderDirectionSettings.RotationIndex(entry.rotation);
                if (index >= 0 && index < draft.DirectionalBehind.Length)
                    draft.DirectionalBehind[index] = entry.behind;
            }
        }

        private static List<ApparelRenderBehindByRotation> BuildDirectionalBehindEntries(RuleDraft draft)
        {
            List<ApparelRenderBehindByRotation> result = new List<ApparelRenderBehindByRotation>();
            for (int i = 0; i < draft.DirectionalBehind.Length; i++)
            {
                if (!draft.DirectionalBehind[i].HasValue) continue;
                result.Add(new ApparelRenderBehindByRotation
                {
                    rotation = RotationFromIndex(i),
                    behind = draft.DirectionalBehind[i].Value
                });
            }
            return result;
        }

        private static Rot4 RotationFromIndex(int index)
        {
            switch (index)
            {
                case 0: return Rot4.North;
                case 1: return Rot4.East;
                case 2: return Rot4.South;
                case 3: return Rot4.West;
                default: return Rot4.North;
            }
        }

        private static void AddDraftAreas(RuleDraft draft, IEnumerable<ApparelRenderArea> areas)
        {
            if (areas == null) return;
            foreach (ApparelRenderArea area in areas)
                if (Enum.IsDefined(typeof(ApparelRenderArea), area))
                    draft.Areas.Add(area);
        }

        private static bool TryGetBuiltInRenderDefault(
            string defName, out bool behind, out ApparelRenderArea[] areas)
        {
            behind = false;
            areas = Array.Empty<ApparelRenderArea>();
            switch (defName)
            {
                case "Middle":
                case "Shell":
                    behind = true;
                    areas = new[] { ApparelRenderArea.TorsoUpper, ApparelRenderArea.TorsoLower };
                    return true;
                case "Belt":
                    areas = new[] { ApparelRenderArea.WaistAccessory };
                    return true;
                case "Overhead":
                    areas = new[] { ApparelRenderArea.HeadTop };
                    return true;
                case "EyeCover":
                    areas = new[] { ApparelRenderArea.Eyes };
                    return true;
                default:
                    return false;
            }
        }

        private void DrawApparelPane(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            ApparelLayerDef selected = GetSelectedLayer();
            string heading = selected == null
                ? "LillyApparelLayerManager.Apparel".Translate()
                : selected.LabelCap + " - " + "LillyApparelLayerManager.Apparel".Translate();
            Rect title = new Rect(inner.x, inner.y, inner.width, 24f);
            Widgets.Label(title, Text.ClampTextWithEllipsis(title, heading));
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
            int count = dirtyRenderRuleDefNames.Count;
            foreach (ApparelLayerDef layer in allLayers)
                if (!inputBuffers.TryGetValue(layer.defName, out string text)
                    || !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    || value != layer.drawOrder) count++;
            return count;
        }

        private void DiscardPendingChanges()
        {
            LoadInputBuffers();
            LoadRenderDrafts();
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
            int renderRulesChanged = SaveRenderRules();
            mod.Settings.EnsureDefaults();
            mod.WriteSettings();
            if (renderRulesChanged > 0)
                ApparelRenderCoverageUtility.NotifyRenderingRulesChanged();

            LoadInputBuffers();
            LoadRenderDrafts();
            Messages.Message(
                "LillyApparelLayerManager.AppliedCountWithRules".Translate(changed, renderRulesChanged),
                MessageTypeDefOf.PositiveEvent,
                false);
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