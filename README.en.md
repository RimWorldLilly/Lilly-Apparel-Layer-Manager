# Lilly Apparel Layer Manager

A RimWorld 1.7 mod for browsing and editing the drawOrder values of loaded ApparelLayerDefs, grouped by the mod that defines each layer.

## Features
- Lists vanilla and mod-added ApparelLayerDefs by their source mod.
- Lets you browse all layers or restrict the layer list to one source mod.
- Shows each layer's original drawOrder alongside its editable value.
- Adds a rendering-defaults column immediately to the right of the layer list for coverage areas, common Behind, and directional Behind.
- Rendering-default edits share the same Apply and Discard lifecycle as drawOrder edits.
- Displays an icon grid of every apparel ThingDef whose apparel.layers contains the selected layer in the far-right column.
- Uses the game's apparel UI icons and labels. Apparel tiles are not rendered as button rows or checkbox lists.
- Apply Now updates loaded layer values, re-sorts worn-apparel lists, invalidates pawn render caches through the vanilla apparel-change notification, and refreshes outfit-stand graphics caches. `[Lilly Apparel Layer Manager][Trace]` logs report changed layer DefNames and the number of pawn/outfit-stand refreshes.
- Settings are saved and applied automatically after Def loading on later launches.
- Overrides for currently missing mods or Defs are preserved.

## How to use
1. Open Lilly Apparel Layer Manager under Options > Mod Settings.
2. Select Open Layer Manager to open the large editor window.
3. Select All Mods or a source mod in the left column.
4. Select an ApparelLayerDef in the layer column and enter an integer drawOrder value.
5. Edit coverage areas, common Behind, and North/East/South/West Behind defaults in the adjacent rendering-defaults column.
6. Inspect apparel icons in the far-right column.
7. Select Apply Now to validate, save, and apply drawOrder and rendering-default changes together.

## Layout
- Left column: source-mod list.
- Center-left column: layer list with original and editable drawOrder values.
- Center-right column: rendering defaults for the selected layer, including coverage areas and common/directional Behind.
- Far-right column: icon grid of apparel using the selected layer.
- Each column keeps its own required search or scroll area. Mod and layer rows remain ordinary selectable rows rather than button tiles.

## Actions
- Apply Now validates and saves drawOrder inputs together with all pending rendering-default changes, then applies them to loaded Defs.
- Reset Order removes saved drawOrder overrides and restores the values captured before this mod applied its settings. Rendering defaults are kept.
- Discard Changes restores both drawOrder inputs and rendering-default drafts to their last applied state.

Closing the editor without applying discards all pending changes from that editor session.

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

They cover glob matching, complete semantic-area containment, head/body render-center classification, ThingDef coverage-source selection, and layer-default precedence. These tests do not replace Harmony IL, Def patch application, or in-game rendering validation.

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
- When a ThingDef has a render extension, its Behind value takes priority. Without the extension, the default comes from the final ApparelLayerDef (`LastLayer`). Multi-layer apparel uses only that last layer for its Behind fallback.
- The original head/body parent tags, meshes, and directional render-worker offset/scale calculations are preserved.
- In the same head/body center, non-Behind apparel with a higher LastLayer.drawOrder suppresses a lower apparel graphic only when it contains every semantic area of the lower item. Exact matches qualify; partial overlap and equal drawOrder do not hide.
- Explicit ThingDef areas take priority; omitted areas (null) inherit the union of defaults from all apparel.layers, while an explicitly empty areas list means no coverage. The global all-area option applies only when the ThingDef extension itself is absent.
- Filtering removes only the apparel node's own draw request and preserves custom child nodes and unrelated render nodes.
- Suppressed apparel requests are restored before vanilla `ParallelPreDraw` recalculates matrices, then filtered again. This keeps hidden apparel in the next evaluation when an external mod changes its LastLayer.drawOrder.
- If another Harmony patch changes the request list after Manager filtering, the Manager restores its unfiltered snapshot and skips occlusion for that frame.
- Code and CI success do not replace actual four-facing and mod-combination testing.

## XML example and custom head layers

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>true</behind>
  </li>
</modExtensions>
```

The Mod Options head-layer patterns match the entire DefName using `*` and `?` wildcards. Vanilla Overhead and EyeCover always use the head render center. Harmony 3.0 is required.

For the public C# classifier and additional examples, see the [English modder integration guide](MODDING_GUIDE.en.md).


## Directional rendering

- Layer defaults and apparel-specific directional Behind overrides are supported. The Manager layer-default editor can configure each facing.
- **renderOrder** and the directional **northOrder/eastOrder/southOrder/westOrder** fields control the relative front/back order between apparel for each facing.
- **visible** and the directional **northVisible/eastVisible/southVisible/westVisible** fields can omit an apparel render node in a selected facing.
- See the [modder integration guide](MODDING_GUIDE.en.md) for the XML schema and precedence rules.
