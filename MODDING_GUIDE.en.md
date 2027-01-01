# Lilly Apparel Layer Manager - Modder Integration Guide

> **Development API notice:** The data model, settings persistence, Mod Options editors, custom head-layer classification, and Behind depth hook are implemented. Behind uses the matching head/body render center and vanilla's behind-render depth. Four-facing in-game depth and head-mesh validation is not complete, and area-based occlusion remains a later stage. Do not release dependent mods until actual RimWorld 1.7 rendering tests are complete.

## 1. Supported version and dependency

- Target game: RimWorld 1.7
- Manager PackageId: `Lilly.ApparelLayerManager`
- Current data extension class: `Lilly.ApparelLayerManager.ApparelRenderCoverageExtension`
- A consuming mod must declare the Manager as a required dependency and load after it. The Manager itself requires Harmony 3.0 (PackageId: brrainz.harmony).

Example About.xml dependency:

```xml
<modDependencies>
  <li>
    <packageId>Lilly.ApparelLayerManager</packageId>
    <displayName>Lilly Apparel Layer Manager</displayName>
    <downloadUrl>https://github.com/RimWorldLilly/Lilly-Apparel-Layer-Manager</downloadUrl>
  </li>
</modDependencies>
<loadAfter>
  <li>Lilly.ApparelLayerManager</li>
</loadAfter>
```

A Def that references this extension cannot resolve its class when the Manager is absent. Do not declare the dependency as optional.

## 2. Declare coverage on a ThingDef

Add the extension to the apparel ThingDef's `modExtensions`:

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

- `areas`: the semantic regions this apparel covers. Multiple values are allowed.
- `Behind`: requests rendering behind the base pawn graphic in the matching head/body render center.
- An empty `areas` list is an explicit no-coverage override. It does not fall back to the ApparelLayerDef default.
- If `Behind` is omitted, its C# bool default is `false`.
- If the extension is omitted entirely, the user's ApparelLayerDef defaults or global extension-less-apparel option apply.

## 3. Supported area identifiers

| Area ID | Render center | Meaning |
|---|---|---|
| `TorsoUpper` | Body | Upper-body clothing |
| `TorsoLower` | Body | Lower-body clothing |
| `ChestAccessory` | Body | Chest accessory |
| `WaistAccessory` | Body | Waist accessory |
| `BackAccessory` | Body | Back accessory |
| `Eyes` | Head | Eyes |
| `Ears` | Head | Ears |
| `HeadTop` | Head | Top-of-head and hat area |

These are not inferred from texture pixels or anatomical body parts. They are semantic labels selected by the apparel author to describe the intended graphic coverage. `bodyPartGroups` are not used to infer coverage areas.

## 4. Recommended examples

### Back accessory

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

### Chest accessory

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>ChestAccessory</li>
    </areas>
  </li>
</modExtensions>
```

### Outer garment covering both upper and lower body regions

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>TorsoUpper</li>
      <li>TorsoLower</li>
    </areas>
  </li>
</modExtensions>
```

These snippets document the XML schema. Behind is connected through a postfix on the final Harmony render-worker altitude calculation. The original head/body parent tag, mesh, directional worker, and its offsets/scales are preserved. Area occlusion is not implemented, and in-game rendering validation is still pending.

## 5. Apparel without the extension

When a ThingDef has no extension, the user's Manager settings apply.

1. When **Treat apparel without ApparelRenderCoverageExtension as covering all areas** is enabled, the apparel is treated as covering every area within its own head/body render center.
2. When the global option is disabled, the user-configured ApparelLayerDef areas and Behind defaults apply.
3. If no layer default exists, the apparel has no coverage areas.
4. For apparel without an extension, the Behind fallback comes from the last ApparelLayerDef in `apparel.layers` (`LastLayer`). Multi-layer apparel uses only that final layer for Behind; the global all-area coverage option is independent.

When a ThingDef extension exists, its `Behind` value always wins, including an explicit `false`.

Initial vanilla defaults:

| ApparelLayerDef | Initial areas | Behind |
|---|---|---|
| `OnSkin` | Unconfigured | false |
| `Middle` | `TorsoUpper`, `TorsoLower` | true |
| `Shell` | `TorsoUpper`, `TorsoLower` | true |
| `Belt` | `WaistAccessory` | false |
| `Overhead` | `HeadTop` | false |
| `EyeCover` | `Eyes` | false |

These are starting defaults by layer. Use the ThingDef extension to specify apparel-specific exceptions.

## 6. Custom head layers

Vanilla `Overhead` and `EyeCover` are always treated as head-attached layers.

The default custom patterns are:

- `*_Overhead`
- `*_EyeCover`

A custom ApparelLayerDef named `MyMod_Overhead` or `MyMod_EyeCover` can therefore match the default head-layer convention. Users can edit the patterns in Mod Options, so consuming mods should document that these defaults can be changed.

Other mods can reuse the classifier by referencing the Manager assembly and calling its public API:

```csharp
using Lilly.ApparelLayerManager;
using RimWorld;

public static bool UsesHeadRenderCenter(ApparelLayerDef layer)
{
    return ApparelLayerRenderUtility.IsHeadAttachedLayer(layer);
}

public static bool MatchesLayerConvention(string defName)
{
    return ApparelLayerRenderUtility.MatchesPattern(defName, "*_Overhead");
}
```

Public API:
- IsHeadAttachedLayer(ApparelLayerDef): classifies vanilla Overhead/EyeCover and layers matching the current Manager patterns.
- IsHeadAttachedLayerDefName(string): performs the same classification from a DefName string.
- MatchesPattern(string, string): case-insensitive glob matching against the entire value. An asterisk matches zero or more characters; a question mark matches one character.

## 7. Behavioral limits

- Occlusion uses semantic full-coverage set inclusion. It does not inspect transparent pixels, directional silhouettes, or texture masks.
- Head and body areas belong to separate render centers and do not occlude each other.
- The API is rendering-only. It does not change apparel eligibility, layer conflicts, armor, insulation, crafting, inventory, or save data.
- Items with the same drawOrder do not occlude each other. Partial area overlap does not hide an entire apparel item.
- Before release, test all four facings, portraits, beds, crawling, modified Pawn render trees, and combinations with other render-patching mods.

## 8. API change policy

The XML class name, enum identifiers, and field names in this document are public contracts used by external Defs. Review compatibility before renaming them or removing area values, and update this guide and consumer examples in the same change. When a public C# utility API is added, document its signatures and usage conditions here.
