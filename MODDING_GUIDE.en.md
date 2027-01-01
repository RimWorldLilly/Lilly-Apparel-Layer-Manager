# Lilly Apparel Layer Manager - Modder Integration Guide

> **Development API notice:** The data model, settings persistence, Mod Options editors, custom head-layer classification, common/directional Behind, directional render order and visibility, and semantic area-based occlusion are implemented. Apparel occlusion uses final directional render depth within the same render center. Four-facing in-game rendering and mod-combination validation are still pending; do not release dependent mods before those tests are complete.

## 1. Supported version and dependency

- Target game: RimWorld 1.7
- Manager PackageId: `Lilly.ApparelLayerManager`
- Recommended data extension class: `Lilly.ALM.RenderExtension` (usable on both ThingDef apparel and ApparelLayerDef)
- Legacy classes `Lilly.ApparelLayerManager.ApparelRenderCoverageExtension` (ThingDef) and `Lilly.ApparelLayerManager.ApparelLayerRenderDefaultsExtension` (ApparelLayerDef) remain supported. Existing XML keeps working unchanged.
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

## 2. Unified extension `Lilly.ALM.RenderExtension`

One class can be attached to both apparel ThingDefs and ApparelLayerDefs. **Omitted fields inherit automatically**, so a value declared on the layer does not need to be repeated on every apparel base.

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>true</behind>
    <southBehind>true</southBehind>
    <renderOrder>350</renderOrder>
    <southOrder>320</southOrder>
  </li>
</modExtensions>
```

| XML field | Meaning | When omitted |
|---|---|---|
| `<areas>` | Coverage areas. Comma-separate multiple values (`TorsoUpper,TorsoLower`) | Inherit union of layer defaults |
| `<behind>` | Common Behind for all facings | Inherit layer common value |
| `<northBehind>` `<eastBehind>` `<southBehind>` `<westBehind>` | Directional Behind. Declare only the facings you need | Fall back to common value, then layer directional value |
| `<renderOrder>` | Common render order (0-100) | Inherit layer common value, then vanilla |
| `<northOrder>` … `<westOrder>` | Directional render order | Fall back to common value |

- Comma-separating `areas` declares multiple regions on one line.
- A directional Behind field overrides the common `<behind>` value.
- `visibilityByRotation` (directional visibility) is not part of the unified class. Use the legacy class for it (see 11.3).

### Inheritance precedence

Per field, resolution walks `apparel (child) → apparel (base) → layer → none (default behavior)`. For Behind, a directional field is applied before the common field. This matches the existing resolver rules; only the notation is shorter.

## 3. Declare coverage on a ThingDef

Add the unified extension to the apparel ThingDef's `modExtensions`:

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>true</behind>
  </li>
</modExtensions>
```

- `areas`: the semantic regions this apparel covers. Multiple values are comma-separated.
- Omitting the `areas` element inherits the union of all defaults from the apparel's `apparel.layers`.
- In the unified class, an empty `<areas></areas>` means no coverage. The legacy empty `<areas />` list has the same explicit-override meaning.
- `behind` requests rendering behind the base pawn graphic in the matching head/body render center. If omitted, the inherited value is used.
- If the extension itself is absent, the global all-area option applies when enabled; otherwise the apparel inherits the union of its layer defaults.

### Declare defaults on an ApparelLayerDef

Declare shared defaults inside the `modExtensions` element of the mod's `ApparelLayerDef`. Use the same unified class:

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <southBehind>true</southBehind>
  </li>
</modExtensions>
```

This extension supplies defaults to apparel using the layer when the apparel does not explicitly define the field. Manager Mod Options can save a user override. Removing that override restores the Def-authored values.

Layer-default precedence:

1. The layer's user override saved by Manager Mod Options.
2. The `Lilly.ALM.RenderExtension` or legacy `ApparelLayerRenderDefaultsExtension` on the `ApparelLayerDef`.
3. No coverage areas when neither source defines a value.

Explicit ThingDef `areas` take priority over layer defaults. If the ThingDef extension exists but omits the `areas` element, the apparel inherits the union of defaults from all of its `apparel.layers`.

### Legacy classes (still supported)

Existing XML keeps working. When both classes are present, values explicitly set on the legacy class win and the unified class fills omitted fields.

Legacy ThingDef class:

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

Legacy ApparelLayerDef class:

```xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelLayerRenderDefaultsExtension">
    <areas>
      <li>BackAccessory</li>
    </areas>
    <Behind>false</Behind>
  </li>
</modExtensions>
```

## 4. Supported area identifiers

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

## 5. Recommended examples

### Back accessory (declare the default on the layer)

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <southBehind>true</southBehind>
  </li>
</modExtensions>
```

Apparel bases inherit the layer default, so they need no extension. Declare only the fields a base wants to change.

### Chest accessory

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>ChestAccessory</areas>
  </li>
</modExtensions>
```

### Outer garment covering both upper and lower body regions

```xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>TorsoUpper,TorsoLower</areas>
  </li>
</modExtensions>
```

These snippets document the XML schema. Behind is connected through a postfix on the final Harmony render-worker altitude calculation. Area occlusion is connected after PawnRenderTree builds its draw-request cache. The patch removes only the occluded Apparel node's own graphic request and preserves child-node requests. In-game rendering validation is still pending.

## 6. Coverage and Behind default resolution

Coverage areas use the following precedence:

1. If the ThingDef extension explicitly contains `areas`, only that list is used. An explicitly empty list means no coverage.
2. If the ThingDef extension is absent, or exists but omits the `areas` element, the union of defaults declared on every ApparelLayerDef in `apparel.layers` is used.
3. If none of those layers declares areas, the apparel has no coverage areas.
4. The global option **Treat apparel without extension as covering all areas** applies only when the ThingDef extension itself is absent. When enabled, it uses all semantic areas in that apparel's head/body render center. If the extension exists but omits `areas`, the layer-default union takes precedence over the global option.

Behind is independent of coverage. When the ThingDef extension exists, its common and directional Behind values are authoritative. Without the extension, the final ApparelLayerDef in `apparel.layers` (`LastLayer`) supplies the fallback. The global all-area option does not affect Behind.

Vanilla starting values are declared as data in `Patches/ApparelLayerRenderDefaults.xml`, which adds an extension to Core ApparelLayerDefs. They are not seeded by C# hard-coded tables:

| ApparelLayerDef | Initial areas | Behind |
|---|---|---|
| `OnSkin` | Unconfigured | false |
| `Middle` | `TorsoUpper`, `TorsoLower` | true |
| `Shell` | `TorsoUpper`, `TorsoLower` | true |
| `Belt` | `WaistAccessory` | false |
| `Overhead` | `HeadTop` | false |
| `EyeCover` | `Eyes` | false |

These are layer defaults. Use the ThingDef extension for apparel-specific exceptions.

## 7. Custom head layers

Vanilla `Overhead` and `EyeCover` are always treated as head-attached layers.

The default custom patterns are:

- `*_Overhead`
- `*_EyeCover`
- `*_Earrings`

A custom ApparelLayerDef named `MyMod_Overhead`, `MyMod_EyeCover`, or `MyMod_Earrings` can therefore match the default head-layer convention. Users can edit the patterns in Mod Options, so consuming mods should document that these defaults can be changed.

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

## 8. Occlusion rules

- Apparel render priority uses the final ApparelLayerDef (`LastLayer.drawOrder`). A numerically higher layer can act as the front occluder.
- Only apparel with `Behind=false` can be an occlusion source. A higher-drawOrder non-Behind apparel suppresses a lower apparel graphic only when both belong to the same head/body render center and the source contains every target area.
- Exact area-set matches qualify. Partial overlap never hides the entire lower item. Equal drawOrder does not suppress either item.
- Behind apparel is not an occlusion source, but a higher normal apparel item may suppress it when all of its areas are covered.
- Empty area sets are neither occlusion sources nor targets. Head and body areas never occlude each other.
- The patch filters the PawnRenderTree draw-request cache after vanilla builds it. It removes only the occluded Apparel node's own graphic request and retains child-node requests and unrelated render nodes. Settings and drawOrder changes invalidate pawn graphics so the decision is recalculated.

## 9. Behavioral limits

- Occlusion uses semantic full-coverage set inclusion. It does not inspect transparent pixels, directional silhouettes, or texture masks.
- Head and body areas belong to separate render centers and do not occlude each other.
- The API is rendering-only. It does not change apparel eligibility, layer conflicts, armor, insulation, crafting, inventory, or save data.
- Items with the same drawOrder do not occlude each other. Partial area overlap does not hide an entire apparel item.
- Before release, test all four facings, portraits, beds, crawling, modified Pawn render trees, and combinations with other render-patching mods.

## 10. API change policy

The XML class name, enum identifiers, and field names in this document are public contracts used by external Defs. Review compatibility before renaming them or removing area values, and update this guide and consumer examples in the same change. When a public C# utility API is added, document its signatures and usage conditions here.

The unified class `Lilly.ALM.RenderExtension` is the new notation; the two legacy classes are retained for compatibility. Legacy fields (`Behind`, `behindByRotation`, `renderOrderByRotation`, `visibilityByRotation`) keep working. The `inheritLayerBehindDefaultsForMissingRotations` flag no longer affects resolution and does not need to be written in new XML (leaving it in existing XML is harmless).

## 11. Directional rendering settings

The Manager can independently control apparel Behind depth, relative render order, and visibility for each pawn facing. Directions use the pawn's facing: **North** is the back view, **South** is the front view, and **East**/**West** are the two side views. During crawling head flips, the effective direction follows the apparel worker's actual `LayerFor` behavior. For south-facing crawling, vanilla changes the render parms to `facing=North` and `flipHead=true`; head apparel and body apparel with `oppositeFacingLayerWhenFlipped=true` therefore resolve directional Behind/Render Order against South. Body apparel without that property keeps North.

Defaults can be supplied by an ApparelLayerDef. Individual apparel can override them on its ThingDef. The recommended notation is the unified class `Lilly.ALM.RenderExtension`. The legacy entry-list notation (`behindByRotation`, etc.) remains supported.

### 11.1 Directional Behind

**Behind=true** places the apparel behind its own matching head or body render center. It does not define the relative order between apparel such as coats, capes, chest accessories, or back accessories. Use **renderOrder** for those relationships.

Unified notation example:

~~~xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <behind>false</behind>
    <northBehind>true</northBehind>
    <southBehind>false</southBehind>
  </li>
</modExtensions>
~~~

Fields:
- **behind**: common value used for all facings.
- **northBehind / eastBehind / southBehind / westBehind**: override the common value for the listed facing only. Facings without a field use the common value, then the layer directional value.

The legacy notation behaves identically:

~~~xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <areas>
      <li>BackAccessory</li>
    </areas>
    <Behind>false</Behind>
    <behindByRotation>
      <li>
        <rotation>North</rotation>
        <behind>true</behind>
      </li>
      <li>
        <rotation>South</rotation>
        <behind>false</behind>
      </li>
    </behindByRotation>
  </li>
</modExtensions>
~~~

When no ThingDef extension is present, the final ApparelLayerDef's Manager user settings, mod-authored directional values, and common Behind default are applied. A ThingDef extension takes priority through its common and directional Behind values. The Manager's layer-default editor also supports a common value and four directional overrides. Each direction cycles through use common value, behind body/head, and normal order.

### 11.2 Directional Render Order

**renderOrder** specifies an absolute pawn render-layer value from 0 to 100. Higher values render in front. Directional fields override the common value for their facing. When no value is specified, the vanilla node layer and **DrawData.LayerForRot** behavior are preserved.

Unified notation example:

~~~xml
<modExtensions>
  <li Class="Lilly.ALM.RenderExtension" MayRequire="Lilly.ApparelLayerManager">
    <areas>BackAccessory</areas>
    <renderOrder>40</renderOrder>
    <northOrder>70</northOrder>
    <southOrder>30</southOrder>
  </li>
</modExtensions>
~~~

The legacy `renderOrderByRotation` entry list remains supported.

Precedence: ThingDef directional value → ThingDef common value → final ApparelLayerDef directional default → layer common default → vanilla. A facing with **Behind=true** is capped behind its matching body/head center regardless of its render order.

### 11.3 Directional Visibility

A **visibilityByRotation** entry with **visible=false** omits the apparel render node for that facing. Missing entries inherit the layer default; if no layer default exists, the apparel remains visible. This field is not part of the unified class; use the legacy class.

~~~xml
<modExtensions>
  <li Class="Lilly.ApparelLayerManager.ApparelRenderCoverageExtension">
    <visibilityByRotation>
      <li>
        <rotation>North</rotation>
        <visible>false</visible>
      </li>
    </visibilityByRotation>
  </li>
</modExtensions>
~~~

When an apparel node is hidden, its render-node children are not appended either. Consider this when the apparel owns child decoration nodes.

### 11.4 Example: coat and cape ordering

Render Order values increase from the item drawn first (farther back) to the item drawn last (closer to the front). The requested example can be represented as follows:

| Pawn facing | Draw first → draw last | Render Order example |
|---|---|---|
| Front (South) | Back accessory → cape → coat | 30 → 40 → 50 |
| Back (North) | Coat → cape → back accessory | 30 → 40 → 50 |
| Side (East/West) | Coat → cape → chest/back accessories | 30 → 40 → 50 |

Higher values render in front. To hide the coat in a selected facing, add **visible=false** for that facing under **visibilityByRotation**. Apparel without a custom value retains vanilla ordering, so use a consistent numeric scheme for all apparel that must participate in the same custom order group.

### 11.5 Public API

~~~csharp
using Lilly.ApparelLayerManager;
using RimWorld;
using Verse;

bool behind = ApparelRenderCoverageUtility.IsBehind(apparel, Rot4.North);
bool visible = ApparelRenderCoverageUtility.IsVisibleInRotation(apparel, Rot4.North);

int order;
if (ApparelRenderCoverageUtility.TryGetRenderOrder(apparel, Rot4.North, out order))
{
    // 'order' is an absolute pawn render-layer value from 0 to 100.
}
~~~

- **IsBehind(Apparel, Rot4)**: returns the resolved Behind value for a facing.
- **TryGetRenderOrder(Apparel, Rot4, out int)**: returns the resolved render-layer value. false means vanilla order should be preserved.
- **IsVisibleInRotation(Apparel, Rot4)**: returns whether the apparel should be visible for a facing.

These settings affect rendering only. They do not modify apparel wearability, layer conflicts, stats, armor, insulation, crafting, inventory, or save data.
