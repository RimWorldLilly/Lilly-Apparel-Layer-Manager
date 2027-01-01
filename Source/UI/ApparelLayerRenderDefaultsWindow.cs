using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.ApparelLayerManager.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.ApparelLayerManager.UI
{
    public sealed class ApparelLayerRenderDefaultsWindow : Window
    {
        private const float ModPaneWidth = 320f;
        private const float SearchHeight = 26f;
        private const float HeaderHeight = 24f;
        private const float LayerRowHeight = 30f;
        private const float AreaRowHeight = 31f;
        private const float GroupGap = 9f;

        private readonly ApparelLayerManagerMod mod;
        private readonly List<ApparelLayerDef> allLayers = new List<ApparelLayerDef>();
        private readonly Dictionary<string, RuleDraft> drafts =
            new Dictionary<string, RuleDraft>(StringComparer.Ordinal);
        private readonly HashSet<string> dirtyDefNames =
            new HashSet<string>(StringComparer.Ordinal);

        private string selectedDefName;
        private string search = string.Empty;
        private Vector2 layerScroll;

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

        private sealed class ModGroup
        {
            public string Key;
            public string Name;
            public readonly List<ApparelLayerDef> Layers = new List<ApparelLayerDef>();
        }

        public ApparelLayerRenderDefaultsWindow(ApparelLayerManagerMod mod)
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

            allLayers.AddRange(DefDatabase<ApparelLayerDef>.AllDefsListForReading
                .Where(layer => layer != null && !string.IsNullOrWhiteSpace(layer.defName))
                .OrderBy(layer => ModKey(layer.modContentPack), StringComparer.OrdinalIgnoreCase)
                .ThenBy(layer => layer.drawOrder)
                .ThenBy(layer => layer.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(layer => layer.defName, StringComparer.Ordinal));

            foreach (ApparelLayerDef layer in allLayers)
                drafts[layer.defName] = CreateDraft(layer.defName);

            if (allLayers.Count > 0)
                selectedDefName = allLayers[0].defName;
        }

        public override Vector2 InitialSize => new Vector2(
            Mathf.Min(Verse.UI.screenWidth - 24f, 1080f),
            Mathf.Min(Verse.UI.screenHeight - 48f, 760f));

        protected override float Margin => 0f;

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawMenuSection(inRect);
            Rect content = inRect.ContractedBy(8f);
            Rect heading = new Rect(content.x, content.y, content.width, 30f);
            Widgets.Label(heading, "LillyApparelLayerManager.LayerDefaultsWindowTitle".Translate());

            float paneY = heading.yMax + 5f;
            float footerHeight = 38f;
            float paneHeight = content.yMax - paneY - footerHeight - 7f;
            float leftWidth = Mathf.Min(ModPaneWidth, content.width * 0.38f);
            Rect left = new Rect(content.x, paneY, leftWidth, paneHeight);
            Rect right = new Rect(left.xMax + 8f, paneY, content.xMax - left.xMax - 8f, paneHeight);

            DrawLayerPane(left);
            DrawRuleEditor(right);
            DrawFooter(new Rect(content.x, content.yMax - footerHeight, content.width, footerHeight));
        }

        private void DrawLayerPane(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Rect title = new Rect(inner.x, inner.y, inner.width, 22f);
            Widgets.Label(title, "LillyApparelLayerManager.AvailableLayers".Translate());

            Rect searchRect = new Rect(inner.x, title.yMax + 2f, inner.width, SearchHeight);
            const float searchLabelWidth = 52f;
            Widgets.Label(
                new Rect(searchRect.x, searchRect.y, searchLabelWidth, searchRect.height),
                "LillyApparelLayerManager.Search".Translate());
            string updated = Widgets.TextField(
                new Rect(searchRect.x + searchLabelWidth, searchRect.y,
                    Mathf.Max(1f, searchRect.width - searchLabelWidth), searchRect.height),
                search);
            if (updated != search)
            {
                search = updated;
                layerScroll = Vector2.zero;
                EnsureSelectedLayerVisible();
            }

            Rect listRect = new Rect(inner.x, searchRect.yMax + 4f,
                inner.width, inner.yMax - searchRect.yMax - 4f);
            List<ModGroup> groups = BuildVisibleGroups();
            float viewHeight = 0f;
            foreach (ModGroup group in groups)
                viewHeight += HeaderHeight + group.Layers.Count * LayerRowHeight + GroupGap;

            float viewWidth = Mathf.Max(1f, listRect.width - 18f);
            Rect viewRect = new Rect(0f, 0f, viewWidth, Mathf.Max(listRect.height, viewHeight));
            Widgets.BeginScrollView(listRect, ref layerScroll, viewRect);

            float y = 0f;
            foreach (ModGroup group in groups)
            {
                Text.Font = GameFont.Tiny;
                Rect groupHeader = new Rect(3f, y, viewWidth - 6f, HeaderHeight);
                    Color oldColor = GUI.color;
                GUI.color = ColoredText.SubtleGrayColor;
                Widgets.Label(groupHeader, group.Name);
                GUI.color = oldColor;
                Text.Font = GameFont.Small;
                y += HeaderHeight;

                foreach (ApparelLayerDef layer in group.Layers)
                {
                    Rect row = new Rect(0f, y, viewWidth, LayerRowHeight);
                    if (string.Equals(selectedDefName, layer.defName, StringComparison.Ordinal))
                        Widgets.DrawHighlightSelected(row);
                    Widgets.DrawHighlightIfMouseover(row);
                    Rect label = new Rect(row.x + 7f, row.y + 2f, row.width - 14f, row.height - 4f);
                    Widgets.Label(label, Text.ClampTextWithEllipsis(label, layer.LabelCap.ToString()));
                    TooltipHandler.TipRegion(row,
                        layer.LabelCap + "\nDefName: " + layer.defName
                        + "\nMod: " + group.Name);
                    if (Widgets.ButtonInvisible(row))
                    {
                        selectedDefName = layer.defName;
                    }
                    y += LayerRowHeight;
                }
                y += GroupGap;
            }

            if (groups.Count == 0)
                Widgets.Label(new Rect(6f, 6f, viewWidth - 12f, 30f),
                    "LillyApparelLayerManager.NoLayers".Translate());

            Widgets.EndScrollView();
        }

        private List<ModGroup> BuildVisibleGroups()
        {
            IEnumerable<ApparelLayerDef> filtered = allLayers.Where(layer =>
                Contains(layer.LabelCap.ToString(), search)
                || Contains(layer.defName, search)
                || Contains(ModName(layer.modContentPack), search)
                || Contains(layer.modContentPack == null ? null : layer.modContentPack.PackageId, search));

            List<ModGroup> groups = filtered
                .GroupBy(layer => ModKey(layer.modContentPack), StringComparer.Ordinal)
                .Select(group =>
                {
                    ModGroup entry = new ModGroup
                    {
                        Key = group.Key,
                        Name = ModName(group.First().modContentPack)
                    };
                    entry.Layers.AddRange(group);
                    return entry;
                })
                .ToList();

            groups.Sort((a, b) =>
            {
                if (a.Key == "__CORE__" && b.Key != "__CORE__") return -1;
                if (b.Key == "__CORE__" && a.Key != "__CORE__") return 1;
                return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
            });
            return groups;
        }

        private void DrawRuleEditor(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(12f);
            ApparelLayerDef layer = GetSelectedLayer();
            if (layer == null)
            {
                Widgets.Label(new Rect(inner.x, inner.y, inner.width, 34f),
                    "LillyApparelLayerManager.SelectLayerForDefaults".Translate());
                return;
            }

            RuleDraft draft = GetDraft(layer.defName);
            float y = inner.y;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, y, inner.width, 28f), layer.LabelCap.ToString());
            Text.Font = GameFont.Small;
            y += 28f;

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, y, inner.width, 20f),
                "LillyApparelLayerManager.LayerIdentity".Translate(
                    layer.defName, ModName(layer.modContentPack)));
            Text.Font = GameFont.Small;
            y += 24f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 22f),
                draft.SourceKey.Translate());
            y += 26f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyApparelLayerManager.CoverageAreasIntro".Translate());
            y += 24f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyApparelLayerManager.BodyCoverageGroup".Translate());
            y += 24f;
            foreach (ApparelRenderArea area in BodyAreas)
            {
                DrawAreaCheckbox(inner, ref y, layer.defName, draft, area);
            }

            y += 4f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyApparelLayerManager.HeadCoverageGroup".Translate());
            y += 24f;
            foreach (ApparelRenderArea area in HeadAreas)
            {
                DrawAreaCheckbox(inner, ref y, layer.defName, draft, area);
            }

            y += 4f;
            bool nextBehind = SettingsCheckboxRow.Draw(
                new Rect(inner.x, y, inner.width, AreaRowHeight),
                "LillyApparelLayerManager.BehindDefault".Translate(),
                draft.Behind,
                "LillyApparelLayerManager.BehindDefaultTooltip".Translate());
            if (nextBehind != draft.Behind)
            {
                draft.Behind = nextBehind;
                draft.Configured = true;
                draft.HasUserOverride = true;
                draft.RemoveUserOverride = false;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceUserOverride";
                dirtyDefNames.Add(layer.defName);
            }

            y += AreaRowHeight + 4f;
            Widgets.Label(new Rect(inner.x, y, inner.width, 22f),
                "LillyApparelLayerManager.DirectionBehindGroup".Translate());
            y += 24f;
            for (int i = 0; i < 4; i++)
                DrawDirectionalBehindRow(inner, ref y, layer.defName, draft, i);

            Widgets.Label(
                new Rect(inner.x, y + 4f, inner.width, 42f),
                "LillyApparelLayerManager.LayerRuleScopeNote".Translate());
        }

        private void DrawDirectionalBehindRow(
            Rect inner,
            ref float y,
            string defName,
            RuleDraft draft,
            int rotationIndex)
        {
            string[] rotationKeys =
            {
                "RotationNorth", "RotationEast", "RotationSouth", "RotationWest"
            };
            bool? current = draft.DirectionalBehind[rotationIndex];
            string valueKey = !current.HasValue
                ? "DirectionalBehindInherit"
                : current.Value
                    ? "DirectionalBehindEnabled"
                    : "DirectionalBehindDisabled";

            Rect row = new Rect(inner.x, y, inner.width, AreaRowHeight);
            float labelWidth = inner.width * 0.52f;
            Widgets.Label(
                new Rect(row.x, row.y + 3f, labelWidth - 6f, row.height - 6f),
                ("LillyApparelLayerManager." + rotationKeys[rotationIndex]).Translate());

            string buttonText = ("LillyApparelLayerManager." + valueKey).Translate();
            TooltipHandler.TipRegion(
                new Rect(inner.x, y, inner.width, AreaRowHeight),
                "LillyApparelLayerManager.DirectionalBehindTooltip".Translate());
            if (Widgets.ButtonText(
                new Rect(row.x + labelWidth, row.y + 1f,
                    inner.width - labelWidth, row.height - 2f),
                buttonText))
            {
                // Cycle: inherit -> behind -> normal -> inherit.
                draft.DirectionalBehind[rotationIndex] =
                    !current.HasValue ? (bool?)true
                    : current.Value ? (bool?)false : null;
                draft.Configured = true;
                draft.HasUserOverride = true;
                draft.RemoveUserOverride = false;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceUserOverride";
                dirtyDefNames.Add(defName);
            }

            y += AreaRowHeight;
        }

        private void DrawAreaCheckbox(
            Rect inner,
            ref float y,
            string defName,
            RuleDraft draft,
            ApparelRenderArea area)
        {
            bool current = draft.Areas.Contains(area);
            bool next = SettingsCheckboxRow.Draw(
                new Rect(inner.x, y, inner.width, AreaRowHeight),
                ("LillyApparelLayerManager.Area." + area).Translate(),
                current,
                ("LillyApparelLayerManager.AreaTooltip." + area).Translate());

            if (next != current)
            {
                if (next)
                    draft.Areas.Add(area);
                else
                    draft.Areas.Remove(area);

                draft.Configured = true;
                draft.HasUserOverride = true;
                draft.RemoveUserOverride = false;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceUserOverride";
                dirtyDefNames.Add(defName);
            }
            y += AreaRowHeight;
        }

        private void DrawFooter(Rect rect)
        {
            const float buttonWidth = 142f;
            const float gap = 8f;
            float totalWidth = buttonWidth * 3f + gap * 2f;
            float x = rect.xMax - totalWidth;

            bool canSave = dirtyDefNames.Count > 0;
            if (Widgets.ButtonText(
                new Rect(x, rect.y + 2f, buttonWidth, 32f),
                "LillyApparelLayerManager.SaveRules".Translate(),
                true, true, canSave))
                SaveChanges();
            x += buttonWidth + gap;

            bool hasSelectedRule = !string.IsNullOrEmpty(selectedDefName)
                && GetDraft(selectedDefName).HasUserOverride;
            if (Widgets.ButtonText(
                new Rect(x, rect.y + 2f, buttonWidth, 32f),
                "LillyApparelLayerManager.RemoveRule".Translate(),
                true, true, hasSelectedRule))
                RemoveSelectedRule();
            x += buttonWidth + gap;

            if (Widgets.ButtonText(
                new Rect(x, rect.y + 2f, buttonWidth, 32f),
                "LillyApparelLayerManager.Close".Translate()))
                Find.WindowStack.TryRemove(this, true);
        }

        private void SaveChanges()
        {
            if (dirtyDefNames.Count == 0)
                return;

            mod.Settings.LayerRenderDefaults ??= new List<ApparelLayerRenderDefault>();
            foreach (string defName in dirtyDefNames)
            {
                RuleDraft draft = GetDraft(defName);
                int index = mod.Settings.LayerRenderDefaults.FindIndex(entry =>
                    entry != null && string.Equals(entry.DefName, defName, StringComparison.Ordinal));

                if (draft.RemoveUserOverride)
                {
                    if (index >= 0
                        && mod.Settings.LayerRenderDefaults[index].IsUserOverride)
                    {
                        mod.Settings.LayerRenderDefaults.RemoveAt(index);
                    }
                    continue;
                }

                if (!draft.Configured || !draft.HasUserOverride)
                    continue;

                List<ApparelRenderArea> areas = draft.Areas
                    .OrderBy(area => (int)area)
                    .ToList();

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

            mod.Settings.EnsureDefaults();
            mod.WriteSettings();
            ApparelRenderCoverageUtility.NotifyRenderingRulesChanged();
            dirtyDefNames.Clear();
            Messages.Message(
                "LillyApparelLayerManager.RulesSaved".Translate(),
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        private void RemoveSelectedRule()
        {
            if (string.IsNullOrEmpty(selectedDefName))
                return;

            RuleDraft current = GetDraft(selectedDefName);
            if (!current.HasUserOverride)
                return;

            RuleDraft sourceDefaults = CreateDraft(selectedDefName, true);
            sourceDefaults.RemoveUserOverride = true;
            drafts[selectedDefName] = sourceDefaults;
            dirtyDefNames.Add(selectedDefName);
        }

        private RuleDraft CreateDraft(string defName, bool ignoreUserOverride = false)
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

            bool builtInBehind;
            ApparelRenderArea[] builtInAreas;
            if (TryGetBuiltInDefault(defName, out builtInBehind, out builtInAreas))
            {
                draft.Configured = true;
                draft.Behind = builtInBehind;
                draft.SourceKey = "LillyApparelLayerManager.RuleSourceBuiltInDefault";
                AddDraftAreas(draft, builtInAreas);
            }

            return draft;
        }

        private static void AddDraftBehind(
            RuleDraft draft,
            IEnumerable<ApparelRenderBehindByRotation> entries)
        {
            if (entries == null)
                return;

            foreach (ApparelRenderBehindByRotation entry in entries)
            {
                if (entry == null)
                    continue;

                int index = ApparelRenderDirectionSettings.RotationIndex(entry.rotation);
                if (index >= 0 && index < draft.DirectionalBehind.Length)
                    draft.DirectionalBehind[index] = entry.behind;
            }
        }

        private static List<ApparelRenderBehindByRotation> BuildDirectionalBehindEntries(
            RuleDraft draft)
        {
            List<ApparelRenderBehindByRotation> result =
                new List<ApparelRenderBehindByRotation>();
            for (int i = 0; i < draft.DirectionalBehind.Length; i++)
            {
                if (!draft.DirectionalBehind[i].HasValue)
                    continue;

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
            if (areas == null)
                return;

            foreach (ApparelRenderArea area in areas)
            {
                if (Enum.IsDefined(typeof(ApparelRenderArea), area))
                    draft.Areas.Add(area);
            }
        }

        private static bool TryGetBuiltInDefault(
            string defName,
            out bool behind,
            out ApparelRenderArea[] areas)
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

        private RuleDraft GetDraft(string defName)
        {
            if (!drafts.TryGetValue(defName, out RuleDraft draft))
            {
                draft = CreateDraft(defName);
                drafts[defName] = draft;
            }
            return draft;
        }

        private ApparelLayerDef GetSelectedLayer()
        {
            return string.IsNullOrEmpty(selectedDefName)
                ? null
                : allLayers.FirstOrDefault(layer => string.Equals(
                    layer.defName, selectedDefName, StringComparison.Ordinal));
        }

        private void EnsureSelectedLayerVisible()
        {
            if (string.IsNullOrEmpty(selectedDefName)
                || !allLayers.Any(layer => string.Equals(layer.defName, selectedDefName, StringComparison.Ordinal)
                    && (Contains(layer.LabelCap.ToString(), search)
                        || Contains(layer.defName, search)
                        || Contains(ModName(layer.modContentPack), search)
                        || Contains(layer.modContentPack == null ? null : layer.modContentPack.PackageId, search))))
            {
                selectedDefName = BuildVisibleGroups()
                    .SelectMany(group => group.Layers)
                    .Select(layer => layer.defName)
                    .FirstOrDefault();
            }
        }

        private static bool Contains(string value, string query)
        {
            return string.IsNullOrEmpty(query)
                || (!string.IsNullOrEmpty(value)
                    && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string ModKey(ModContentPack pack)
        {
            if (pack == null) return "__CORE__";
            return string.IsNullOrWhiteSpace(pack.PackageId) ? pack.Name : pack.PackageId;
        }

        private static string ModName(ModContentPack pack)
        {
            return pack == null ? "Core" : pack.Name;
        }
    }
}
