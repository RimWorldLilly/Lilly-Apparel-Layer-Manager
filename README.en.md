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

## Build
- .NET SDK 10
- Assembly-CSharp.dll and UnityStubs.dll from the RimWorld installation root
- Run the repository-root Build.bat or use GitHub Actions

The output assembly is Assemblies/Lilly.ApparelLayerManager.dll.

## License
Copyright (C) 2026 Lilly. GNU General Public License version 3 only (GPL-3.0-only). See LICENSE.


## Modder integration guide

See the [modder integration guide](MODDING_GUIDE.en.md) for the ThingDef XML extension schema and its current development status. Rendering integration is still in development.


## Rendering settings (development)

Mod Options now exposes per-ApparelLayerDef semantic coverage and Behind defaults, extension-less apparel handling, and custom head-layer patterns. **The settings UI and persistence model are present, but runtime render-node integration is still in development.** Do not expect these settings to change rendering until that work is complete.

For XML integration examples, see the [Korean modder guide](MODDING_GUIDE.ko.md) or [English modder guide](MODDING_GUIDE.en.md).


## Custom head-attached apparel layers

The head-layer patterns in Mod Options match the entire DefName using * and ? wildcards. Vanilla Overhead and EyeCover are always classified as head-attached. Harmony 3.0 is required. Actual four-facing in-game rendering still needs validation.

For the public C# classifier and XML extension examples, see the [English modder integration guide](MODDING_GUIDE.en.md).
