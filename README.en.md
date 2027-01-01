# Lilly Apparel Layer Manager

A RimWorld 1.7 mod for browsing and editing the drawOrder values of loaded ApparelLayerDefs, grouped by the mod that defines each layer.

## Features
- Lists vanilla and mod-added ApparelLayerDefs by their source mod.
- Lets you browse all layers or restrict the layer list to one source mod.
- Shows each layer's original drawOrder alongside its editable value.
- Displays an icon grid of every apparel ThingDef whose apparel.layers contains the selected layer.
- Uses the game's apparel UI icons and labels. Apparel tiles are not rendered as button rows or checkbox lists.
- Apply Now updates loaded layer values, re-sorts worn-apparel lists, invalidates pawn render caches through the vanilla apparel-change notification, and refreshes outfit-stand graphics caches. `[Lilly Apparel Layer Manager][Trace]` logs report changed layer DefNames and the number of pawn/outfit-stand refreshes.
- Settings are saved and applied automatically after Def loading on later launches.
- Overrides for currently missing mods or Defs are preserved.

## How to use
1. Open Lilly Apparel Layer Manager under Options > Mod Settings.
2. Select Open Layer Manager to open the large editor window.
3. Select All Mods or a source mod in the left column.
4. Select an ApparelLayerDef in the center column and enter an integer drawOrder value.
5. Inspect the apparel icons in the right column.
6. Select Apply Now to validate, save, and apply all edited values to the running game.

## Layout
- Left column: fixed-width source-mod list.
- Center column: fixed-width layer list with original and editable values.
- Right column: uses the remaining window width for an icon grid of apparel using the selected layer.
- Each column has its own search field and scroll area. Mod and layer rows use ordinary selectable-list presentation rather than button tiles.

## Actions
- Apply Now validates all current layer inputs, stores the overrides, and applies them to loaded Defs.
- Reset All removes every saved layer override and restores the values captured before this mod applied its settings.
- Discard Changes reloads the input fields from the current runtime values without applying the pending edits.

Closing the editor without applying discards edits made in that editor session.

## Scope and compatibility
- This mod edits ApparelLayerDef.drawOrder only. It does not assign a separate draw order to each ThingDef.
- The apparel grid includes a ThingDef when its apparel.layers list contains the selected layer. It does not filter only by LastLayer.
- Runtime changes affect loaded Defs. Saved values are applied again after Def loading on the next game launch.
- Current pawns have their worn-apparel order refreshed. Apparel graphics cached by outfit stands on loaded maps are also regenerated.
- Another mod that changes the same drawOrder at runtime may override these values depending on execution order. Check mod load order and application timing when combining such mods.
- RimWorld 1.7 only. Harmony 3.0 is required.

## Pure logic regression tests

Run tests that do not require game assemblies with:

```powershell
dotnet run --project Tests/Lilly.ApparelLayerManager.Tests.csproj --configuration Release
```

They cover glob matching, complete semantic-area containment, and head/body render-center classification. These tests do not replace Harmony IL or in-game rendering validation.

## Build
- .NET SDK 10
- Assembly-CSharp.dll and UnityStubs.dll from the RimWorld installation root
- Run the repository-root Build.bat or use GitHub Actions

The output assembly is Assemblies/Lilly.ApparelLayerManager.dll.

## License
Copyright (C) 2026 Lilly. GNU General Public License version 3 only (GPL-3.0-only). See LICENSE.


## Modder integration guide

See the [modder integration guide](MODDING_GUIDE.en.md) for the ThingDef XML extension schema and API usage conditions.

## Rendering feature status

- Common and directional Behind settings are supported. North/East/South/West can independently place apparel behind its body/head center.
- Directional Render Order and Visibility can be supplied through ThingDef and layer extensions. Higher Render Order values draw in front.
- When a ThingDef has `ApparelRenderCoverageExtension`, its `Behind` value takes priority. Without the extension, the default comes from the final ApparelLayerDef (`LastLayer`). Multi-layer apparel uses only that last layer for its Behind fallback.
- The original head/body parent tags, meshes, and directional render-worker offset/scale calculations are preserved.
- In the same head/body center, non-Behind apparel with a higher LastLayer.drawOrder suppresses a lower apparel graphic only when it contains every semantic area of the lower item. Exact matches qualify; partial overlap and equal drawOrder do not hide.
- Apparel without an extension uses the global all-area option or the union of configured defaults from all apparel.layers. An extension takes priority, and an empty areas list explicitly means no coverage.
- Filtering removes only the apparel node's own draw request and preserves custom child nodes and unrelated render nodes.
- Suppressed apparel requests are restored before vanilla `ParallelPreDraw` recalculates matrices, then filtered again. This keeps hidden apparel in the next evaluation when an external mod changes its LastLayer.drawOrder.
- If another Harmony patch changes the request list after Manager filtering, the Manager restores its unfiltered snapshot and skips occlusion for that frame.
- Code and CI success do not replace actual four-facing and mod-combination testing.

## XML example and custom head layers

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>BackAccessory</li>
    </areas>
    <Behind>true</Behind>
  </li>
</modExtensions>
```

The Mod Options head-layer patterns match the entire DefName using `*` and `?` wildcards. Vanilla Overhead and EyeCover always use the head render center. Harmony 3.0 is required.

For the public C# classifier and additional examples, see the [English modder integration guide](MODDING_GUIDE.en.md).


## Directional rendering

- Layer defaults and apparel-specific directional Behind overrides are supported. The Manager layer-default editor can configure each facing.
- **renderOrder** / **renderOrderByRotation** control the relative front/back order between apparel for each facing.
- **visibilityByRotation** can omit an apparel render node in a selected facing.
- See the [modder integration guide](MODDING_GUIDE.en.md) for the XML schema and precedence rules.
